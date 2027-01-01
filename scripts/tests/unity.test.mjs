import assert from "node:assert/strict";
import * as realFs from "node:fs";
import { join } from "node:path";
import { describe, it } from "node:test";
import {
  buildStale, checkCoverage, coverageClasses, editorOpen, envelope, errorCode, gateArgs, GATES, listFiles, main,
  OPEN_EDITOR_MESSAGE, paths, runGate, smokeArgs, SMOKE_TIMEOUT_MS, summary, testCounts, VERIFY_ORDER,
} from "../unity.mjs";
import { sink, tempRepo } from "./helpers.mjs";

const json = (value) => JSON.stringify(value);
const NO_EDITOR = { exitCode: 6, stdout: json({ success: false, errors: [{ code: "STATUS_NO_INSTANCES" }] }) };
const READY_EDITOR = { exitCode: 0, stdout: json({ success: true, errors: [] }) };
const OK = { exitCode: 0, stdout: json({ success: true, errors: [] }) };
const RESULTS = '<?xml version="1.0"?><test-run id="2" total="5" passed="4" failed="1" skipped="0"></test-run>';

/** A fake CLI: `status` answers from `editor`, every other call from `responses[verb]`; records calls. */
function fakeCli({ editor = NO_EDITOR, responses = {}, onCall = () => {} } = {}) {
  const calls = [];
  const cli = (args) => {
    calls.push(args);
    if (args[0] === "status") return editor;
    onCall(args);
    return responses[args[0]] ?? OK;
  };
  return { cli, calls };
}

function opencover(modules) {
  const body = modules.map(({ name, classes }) => `<Module><ModuleName>${name}</ModuleName><Classes>${classes
    .map(([full, cov, points = 10]) => `<Class><Summary numSequencePoints="${points}" sequenceCoverage="${cov}" /><FullName>${full}</FullName></Class>`)
    .join("")}</Classes></Module>`).join("");
  return `<CoverageSession><Modules>${body}</Modules></CoverageSession>`;
}

describe("gateArgs", () => {
  const p = paths("/repo");

  it("builds the CLI arguments of each Unity gate", () => {
    assert.deepEqual(gateArgs("compile", p), ["run", "/repo/game", "--log-file", "/repo/build/unity/compile.log", "--no-tail"]);
    const edit = gateArgs("test:edit", p);
    assert.deepEqual(edit.slice(0, 7), ["test", "/repo/game", "--mode", "EditMode", "--output", "/repo/build/unity/editmode.xml", "--timeout"]);
    assert.ok(edit.includes("--coverage"));
    assert.equal(edit.at(-1), "assemblyFilters:+Golden.Core,+Golden.Config");
    assert.deepEqual(gateArgs("test:play", p), ["test", "/repo/game", "--mode", "PlayMode", "--output", "/repo/build/unity/playmode.xml", "--timeout", "1800"]);
    const build = gateArgs("build", p);
    assert.deepEqual(build.slice(0, 6), ["build", "/repo/game", "--target", "StandaloneOSX", "--execute-method", "Golden.Editor.BuildPlayer.Development"]);
    assert.ok(build.includes("--allow-dirty-build"));
    assert.equal(gateArgs("coverage", p), null);
  });
});

describe("envelopes", () => {
  it("parses JSON and reads the first error code", () => {
    assert.equal(envelope("not json"), null);
    assert.equal(errorCode(""), "UNKNOWN");
    assert.equal(errorCode(json({ errors: [] })), "UNKNOWN");
    assert.equal(errorCode(json({ errors: [{ code: "TEST_TIMED_OUT" }] })), "TEST_TIMED_OUT");
  });

  it("treats any status other than no instances as an open Editor", () => {
    const p = paths("/repo");
    assert.equal(editorOpen(fakeCli({ editor: READY_EDITOR }).cli, p), true);
    assert.equal(editorOpen(fakeCli({ editor: NO_EDITOR }).cli, p), false);
    const pending = { exitCode: 6, stdout: json({ errors: [{ code: "STATUS_PIPELINE_LOAD_PENDING" }] }) };
    assert.equal(editorOpen(fakeCli({ editor: pending }).cli, p), true);
  });
});

describe("result parsing", () => {
  it("reads test counts from NUnit XML", () => {
    assert.deepEqual(testCounts(RESULTS), { passed: 4, failed: 1, skipped: 0 });
    assert.deepEqual(testCounts("<nothing/>"), { passed: 0, failed: 0, skipped: 0 });
  });

  it("reads gated classes from OpenCover XML", () => {
    const xml = opencover([
      { name: "Golden.Core", classes: [["Golden.Core.A", 95.5], ["Golden.Core.Empty", 0, 0], ["Golden.Core.&lt;&gt;c", 10]] },
      { name: "Golden.Runtime", classes: [["Golden.Runtime.B", 10]] },
    ]);
    assert.deepEqual(coverageClasses(xml), [{ name: "Golden.Core.A", coverage: 95.5 }]);
    assert.deepEqual(coverageClasses("<CoverageSession/>"), []);
    assert.deepEqual(coverageClasses("<Module><ModuleName>Golden.Config</ModuleName><Class></Class></Module>"), []);
  });
});

describe("coverage gate", () => {
  it("fails with no results", () => {
    const root = tempRepo();
    assert.deepEqual(checkCoverage(realFs, paths(root)), { ok: false, detail: "no coverage results; run test:edit first" });
    assert.deepEqual(listFiles(realFs, join(root, "missing")), []);
  });

  it("keeps each class's best figure, names the lowest class and fails below 90", () => {
    const root = tempRepo({
      "build/unity/coverage/game-opencov/EditMode/a.xml": opencover([{ name: "Golden.Core", classes: [["Golden.Core.A", 80], ["Golden.Core.B", 100]] }]),
      "build/unity/coverage/game-opencov/EditMode/b.xml": opencover([{ name: "Golden.Config", classes: [["Golden.Config.C", 92], ["Golden.Core.A", 85]] }]),
      "build/unity/coverage/readme.txt": "ignored",
    });
    const result = checkCoverage(realFs, paths(root));
    assert.equal(result.ok, false);
    assert.equal(result.detail, "lowest Golden.Core.A 85%; below 90%: Golden.Core.A");
  });

  it("passes when every class reaches 90", () => {
    const root = tempRepo({ "build/unity/coverage/a.xml": opencover([{ name: "Golden.Core", classes: [["Golden.Core.A", 90], ["Golden.Core.B", 90]] }]) });
    assert.deepEqual(runGate("coverage", { cli: fakeCli().cli, fs: realFs, root }), { code: 0, detail: "lowest Golden.Core.A 90%" });
  });
});

describe("runGate", () => {
  it("recompiles an open Editor and blocks the other gates", () => {
    const root = tempRepo();
    const { cli, calls } = fakeCli({ editor: READY_EDITOR });
    assert.deepEqual(runGate("compile", { cli, fs: realFs, root }), { code: 0, detail: "" });
    assert.equal(calls[1][0], "recompile");
    for (const gate of ["test:edit", "test:play", "build"]) {
      assert.deepEqual(runGate(gate, { cli, fs: realFs, root }), { code: 3, detail: OPEN_EDITOR_MESSAGE });
    }
  });

  it("compiles in batch mode and fails on compiler errors in the log", () => {
    const root = tempRepo();
    const clean = fakeCli();
    assert.equal(runGate("compile", { cli: clean.cli, fs: realFs, root }).code, 0);
    assert.equal(clean.calls[1][0], "run");
    const log = join(root, "build/unity/compile.log");
    const broken = fakeCli({ onCall: () => realFs.writeFileSync(log, "ok\nAssets/X.cs(1,1): error CS1002: ; expected\n") });
    assert.deepEqual(runGate("compile", { cli: broken.cli, fs: realFs, root }), { code: 1, detail: "1 compiler error(s): Assets/X.cs(1,1): error CS1002: ; expected" });
    const crashed = fakeCli({ responses: { run: { exitCode: 6, stdout: json({ errors: [{ code: "RUN_FAILED" }] }) } } });
    realFs.rmSync(log);
    assert.deepEqual(runGate("compile", { cli: crashed.cli, fs: realFs, root }), { code: 1, detail: "run did not complete (RUN_FAILED)" });
  });

  it("clears earlier coverage results before EditMode tests", () => {
    const root = tempRepo({ "build/unity/coverage/old.xml": "<CoverageSession/>" });
    runGate("test:edit", { cli: fakeCli().cli, fs: realFs, root });
    assert.equal(realFs.existsSync(join(root, "build/unity/coverage/old.xml")), false);
  });

  it("reports test outcomes by exit code", () => {
    const root = tempRepo({ "build/unity/editmode.xml": RESULTS });
    assert.deepEqual(runGate("test:edit", { cli: fakeCli().cli, fs: realFs, root }), { code: 0, detail: "passed 4, failed 1, skipped 0" });
    const failed = fakeCli({ responses: { test: { exitCode: 8, stdout: "{}" } } });
    assert.deepEqual(runGate("test:edit", { cli: failed.cli, fs: realFs, root }), { code: 1, detail: "tests failed; passed 4, failed 1, skipped 0" });
    const timedOut = fakeCli({ responses: { test: { exitCode: 14, stdout: json({ errors: [{ code: "TEST_TIMED_OUT" }] }) } } });
    assert.deepEqual(runGate("test:play", { cli: timedOut.cli, fs: realFs, root }), { code: 1, detail: "run did not complete (TEST_TIMED_OUT)" });
    assert.deepEqual(runGate("test:play", { cli: fakeCli().cli, fs: realFs, root }), { code: 0, detail: "passed 0, failed 0, skipped 0" });
  });

  it("requires the built app", () => {
    const root = tempRepo();
    assert.match(runGate("build", { cli: fakeCli().cli, fs: realFs, root }).detail, /Golden\.app was not produced$/);
    realFs.mkdirSync(join(root, "game/Builds/Development/Golden.app"), { recursive: true });
    assert.deepEqual(runGate("build", { cli: fakeCli().cli, fs: realFs, root }), { code: 0, detail: "" });
    const failed = fakeCli({ responses: { build: { exitCode: 15, stdout: json({ errors: [{ code: "BUILD_FAILED" }] }) } } });
    assert.deepEqual(runGate("build", { cli: failed.cli, fs: realFs, root }), { code: 1, detail: "run did not complete (BUILD_FAILED)" });
  });
});

const BINARY = "game/Builds/Development/Golden.app/Contents/MacOS/Golden";
const PASS_LOG = "Starting\n[Scenario] PASS phase1-loop\nQuit\n";

/** A repository with a source file and a built player, the player newer unless `stale`. */
function builtRepo({ stale = false } = {}) {
  const root = tempRepo({ "game/Assets/A.cs": "class A {}", [BINARY]: "binary" });
  const old = new Date(Date.now() - 60_000);
  const now = new Date();
  realFs.utimesSync(join(root, "game/Assets/A.cs"), stale ? now : old, stale ? now : old);
  realFs.utimesSync(join(root, BINARY), stale ? old : now, stale ? old : now);
  return root;
}

/** A fake player run that writes `log` to the smoke log and exits with `exitCode`. */
function fakeRun(root, { log = PASS_LOG, exitCode = 0, timedOut = false } = {}) {
  const calls = [];
  const run = (command, args, options) => {
    calls.push({ command, args, options });
    if (log !== null) realFs.writeFileSync(join(root, "build/unity/smoke.log"), log);
    return { exitCode, timedOut };
  };
  return { run, calls };
}

describe("smoke gate", () => {
  it("runs the player in batch mode on phase1-loop with a log file", () => {
    assert.deepEqual(smokeArgs(paths("/repo")), ["-batchmode", "-scenario", "phase1-loop", "-quit-on-complete", "-logFile", "/repo/build/unity/smoke.log"]);
  });

  it("finds a missing or older player stale", () => {
    assert.equal(buildStale(realFs, paths(tempRepo())), true);
    assert.equal(buildStale(realFs, paths(builtRepo({ stale: true }))), true);
    assert.equal(buildStale(realFs, paths(builtRepo())), false);
  });

  it("skips the build when fresh and passes on exit 0 with the PASS line", () => {
    const root = builtRepo();
    const { cli, calls } = fakeCli();
    const player = fakeRun(root);
    assert.deepEqual(runGate("smoke", { cli, fs: realFs, root, run: player.run }), { code: 0, detail: "[Scenario] PASS phase1-loop" });
    assert.equal(calls.some((args) => args[0] === "build"), false);
    assert.equal(player.calls[0].command, join(root, BINARY));
    assert.equal(player.calls[0].options.timeoutMs, SMOKE_TIMEOUT_MS);
  });

  it("rebuilds a stale player first and reports a failed rebuild", () => {
    const root = builtRepo({ stale: true });
    const { cli, calls } = fakeCli();
    assert.equal(runGate("smoke", { cli, fs: realFs, root, run: fakeRun(root).run }).code, 0);
    assert.equal(calls.some((args) => args[0] === "build"), true);
    const failed = fakeCli({ responses: { build: { exitCode: 15, stdout: json({ errors: [{ code: "BUILD_FAILED" }] }) } } });
    assert.deepEqual(runGate("smoke", { cli: failed.cli, fs: realFs, root, run: fakeRun(root).run }), { code: 1, detail: "rebuild failed: run did not complete (BUILD_FAILED)" });
  });

  it("fails on exit 1, on a missing PASS line and on the timeout", () => {
    const root = builtRepo();
    const failing = fakeRun(root, { log: "[Scenario] FAIL phase1-loop step 4: no\n", exitCode: 1 });
    assert.deepEqual(runGate("smoke", { cli: fakeCli().cli, fs: realFs, root, run: failing.run }), { code: 1, detail: "exit 1; [Scenario] FAIL phase1-loop step 4: no" });
    const silent = fakeRun(root, { log: null, exitCode: 0 });
    assert.deepEqual(runGate("smoke", { cli: fakeCli().cli, fs: realFs, root, run: silent.run }), { code: 1, detail: "exit 0; no [Scenario] line in the log" });
    const hung = fakeRun(root, { log: "booting\n", exitCode: 1, timedOut: true });
    assert.deepEqual(runGate("smoke", { cli: fakeCli().cli, fs: realFs, root, run: hung.run }), { code: 1, detail: "killed after 300 s; no [Scenario] line in the log" });
  });

  it("does not run with an open Editor, and verify runs it last", () => {
    const root = builtRepo();
    assert.deepEqual(runGate("smoke", { cli: fakeCli({ editor: READY_EDITOR }).cli, fs: realFs, root, run: fakeRun(root).run }), { code: 3, detail: OPEN_EDITOR_MESSAGE });
    assert.equal(VERIFY_ORDER.at(-1), "smoke");
  });
});

describe("main", () => {
  it("rejects unknown gates with exit 2", () => {
    const err = sink();
    assert.equal(main(["deploy"], { cli: fakeCli().cli, fs: realFs, err }), 2);
    assert.equal(main([], { cli: fakeCli().cli, fs: realFs, err: sink() }), 2);
    assert.equal(main(["compile", "extra"], { cli: fakeCli().cli, fs: realFs, err: sink() }), 2);
    assert.match(err.text(), new RegExp(GATES.join("\\|")));
  });

  it("prints one summary line per gate and stops verify at the first failure", () => {
    const root = tempRepo();
    const out = sink();
    let t = 0;
    const { cli, calls } = fakeCli();
    const code = main(["verify"], { cli, fs: realFs, root, out, now: () => (t += 500) });
    assert.equal(code, 1);
    assert.deepEqual(out.text().split("\n").filter(Boolean), [
      "compile PASS 0.5s",
      "test:edit PASS 0.5s passed 0, failed 0, skipped 0",
      "coverage FAIL 0.5s no coverage results; run test:edit first",
    ]);
    assert.equal(calls.some((args) => args[0] === "build"), false);
  });

  it("returns 3 when a gate cannot run and 0 when all pass", () => {
    const root = tempRepo();
    const blocked = sink();
    assert.equal(main(["test:play"], { cli: fakeCli({ editor: READY_EDITOR }).cli, fs: realFs, root, out: blocked }), 3);
    assert.match(blocked.text(), /^test:play NOT RUN \d+\.\ds not run: the Editor has game\/ open/);
    assert.equal(main(["compile"], { cli: fakeCli().cli, fs: realFs, root, out: sink() }), 0);
  });

  it("formats summaries", () => {
    assert.equal(summary("build", { code: 0, detail: "" }, 12.34), "build PASS 12.3s");
    assert.equal(summary("build", { code: 1, detail: "x" }, 1), "build FAIL 1.0s x");
  });
});
