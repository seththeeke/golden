#!/usr/bin/env node
/*
 * Unity gates (docs/specs/00-foundation.md section 3.4). Every gate runs
 * through the Unity CLI with JSON output and reads stdout only. With an
 * Editor open on game/, `compile` recompiles that Editor and the other
 * gates exit 3, because the CLI refuses to test or build an open project.
 */
import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync } from "node:fs";
import { homedir } from "node:os";
import { join } from "node:path";
import { pathToFileURL } from "node:url";
import { ROOT } from "./lib/config.mjs";

export const GATES = ["compile", "test:edit", "coverage", "test:play", "build", "smoke", "verify"];
export const VERIFY_ORDER = ["compile", "test:edit", "coverage", "test:play", "build", "smoke"];
export const SMOKE_SCENARIO = "phase1-loop";
export const SMOKE_TIMEOUT_MS = 300_000;
/** The folders whose changes make the development build stale (docs/specs/11-playground.md rule 3.5.1). */
export const BUILD_INPUTS = ["Assets", "Packages", "ProjectSettings"];
export const COVERAGE_ASSEMBLIES = ["Golden.Core", "Golden.Config"];
export const COVERAGE_MINIMUM = 90;
export const OPEN_EDITOR_MESSAGE = "not run: the Editor has game/ open; run the suite from Window > General > Test Runner";

const COMMON = ["--format", "json", "--non-interactive", "--no-banner"];
const EXIT = { pass: 0, fail: 1, usage: 2, notRun: 3 };

/** Absolute paths every gate reads and writes. */
export function paths(root) {
  const out = join(root, "build", "unity");
  return {
    project: join(root, "game"),
    out,
    compileLog: join(out, "compile.log"),
    buildLog: join(out, "build.log"),
    editModeXml: join(out, "editmode.xml"),
    playModeXml: join(out, "playmode.xml"),
    coverage: join(out, "coverage"),
    app: join(root, "game", "Builds", "Development", "Golden.app"),
    binary: join(root, "game", "Builds", "Development", "Golden.app", "Contents", "MacOS", "Golden"),
    smokeLog: join(out, "smoke.log"),
  };
}

/** The CLI arguments of each gate that calls Unity (section 3.4.2). */
export function gateArgs(gate, p) {
  switch (gate) {
    case "compile":
      return ["run", p.project, "--log-file", p.compileLog, "--no-tail"];
    case "test:edit":
      return [
        "test", p.project, "--mode", "EditMode", "--output", p.editModeXml, "--timeout", "900",
        "--coverage", "--coverage-output", p.coverage,
        "--coverage-options", `assemblyFilters:${COVERAGE_ASSEMBLIES.map((name) => `+${name}`).join(",")}`,
      ];
    case "test:play":
      return ["test", p.project, "--mode", "PlayMode", "--output", p.playModeXml, "--timeout", "1800"];
    case "build":
      return [
        "build", p.project, "--target", "StandaloneOSX", "--execute-method", "Golden.Editor.BuildPlayer.Development",
        "--log-file", p.buildLog, "--no-tail", "--allow-dirty-build", "--no-provenance",
      ];
    default:
      return null;
  }
}

/** The player arguments of the smoke gate (rule 3.5.2). */
export function smokeArgs(p) {
  return ["-batchmode", "-scenario", SMOKE_SCENARIO, "-quit-on-complete", "-logFile", p.smokeLog];
}

/** True when the development player is missing or older than the newest file under game/Assets, Packages or ProjectSettings. */
export function buildStale(fs, p) {
  if (!fs.existsSync(p.binary)) return true;
  const built = fs.statSync(p.binary).mtimeMs;
  return BUILD_INPUTS.some((folder) => listFiles(fs, join(p.project, folder)).some((path) => fs.statSync(path).mtimeMs > built));
}

/** Runs the development player on the smoke scenario and reads its verdict from the log (rules 3.5.2 and 3.5.3). */
export function runSmoke({ cli, fs, root, run }) {
  const p = paths(root);
  if (buildStale(fs, p)) {
    const built = runGate("build", { cli, fs, root, run });
    if (built.code !== EXIT.pass) return { code: built.code, detail: `rebuild failed: ${built.detail}` };
  }
  fs.rmSync(p.smokeLog, { force: true });
  const { exitCode, timedOut } = run(p.binary, smokeArgs(p), { timeoutMs: SMOKE_TIMEOUT_MS });
  const log = fs.existsSync(p.smokeLog) ? fs.readFileSync(p.smokeLog, "utf8") : "";
  const line = /\[Scenario\][^\n]*/.exec(log)?.[0]?.trim() ?? "no [Scenario] line in the log";
  if (timedOut) return { code: EXIT.fail, detail: `killed after ${SMOKE_TIMEOUT_MS / 1000} s; ${line}` };
  const passed = exitCode === 0 && log.includes(`[Scenario] PASS ${SMOKE_SCENARIO}`);
  return { code: passed ? EXIT.pass : EXIT.fail, detail: passed ? line : `exit ${exitCode}; ${line}` };
}

/** Parses a CLI JSON envelope; a missing or broken document yields null. */
export function envelope(stdout) {
  try {
    return JSON.parse(stdout);
  } catch {
    return null;
  }
}

/** The first error code of an envelope, or "UNKNOWN". */
export function errorCode(stdout) {
  return envelope(stdout)?.errors?.[0]?.code ?? "UNKNOWN";
}

/** True when an Editor has the project open, per `unity status`. */
export function editorOpen(cli, p) {
  const { exitCode, stdout } = cli(["status", "--project-path", p.project, ...COMMON]);
  if (exitCode === 0) return true;
  return errorCode(stdout) !== "STATUS_NO_INSTANCES";
}

/** Passed, failed and skipped counts from an NUnit results file. */
export function testCounts(xml) {
  const run = /<test-run\b[^>]*>/.exec(xml)?.[0] ?? "";
  const read = (name) => Number(new RegExp(`\\b${name}="(\\d+)"`).exec(run)?.[1] ?? 0);
  return { passed: read("passed"), failed: read("failed"), skipped: read("skipped") };
}

/** Classes of the gated assemblies with their sequence coverage, from OpenCover XML. */
export function coverageClasses(xml) {
  const classes = [];
  for (const module of xml.match(/<Module\b[\s\S]*?<\/Module>/g) ?? []) {
    const name = /<ModuleName>([^<]+)<\/ModuleName>/.exec(module)?.[1];
    if (!COVERAGE_ASSEMBLIES.includes(name)) continue;
    for (const cls of module.match(/<Class>[\s\S]*?<\/Class>/g) ?? []) {
      const summary = /<Summary\b[^>]*>/.exec(cls)?.[0] ?? "";
      const points = Number(/numSequencePoints="(\d+)"/.exec(summary)?.[1] ?? 0);
      const fullName = /<FullName>([\s\S]*?)<\/FullName>/.exec(cls)?.[1] ?? "";
      if (points === 0 || fullName.includes("&lt;")) continue;
      classes.push({ name: fullName, coverage: Number(/sequenceCoverage="([\d.]+)"/.exec(summary)?.[1] ?? 0) });
    }
  }
  return classes;
}

/** Every file under a directory, recursively. */
export function listFiles(fs, dir) {
  if (!fs.existsSync(dir)) return [];
  return fs.readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    return fs.statSync(path).isDirectory() ? listFiles(fs, path) : [path];
  });
}

/** The coverage gate: every gated class at COVERAGE_MINIMUM or more. */
export function checkCoverage(fs, p) {
  const files = listFiles(fs, p.coverage).filter((path) => path.endsWith(".xml"));
  const classes = files.flatMap((path) => coverageClasses(fs.readFileSync(path, "utf8")));
  if (classes.length === 0) return { ok: false, detail: "no coverage results; run test:edit first" };
  const best = new Map();
  for (const { name, coverage } of classes) best.set(name, Math.max(coverage, best.get(name) ?? 0));
  const [lowest, value] = [...best].sort((a, b) => a[1] - b[1] || a[0].localeCompare(b[0]))[0];
  const below = [...best].filter(([, coverage]) => coverage < COVERAGE_MINIMUM).map(([name]) => name);
  const detail = `lowest ${lowest} ${value}%` + (below.length > 0 ? `; below ${COVERAGE_MINIMUM}%: ${below.join(", ")}` : "");
  return { ok: below.length === 0, detail };
}

function testResult(result, fs, xmlPath) {
  const counts = fs.existsSync(xmlPath) ? testCounts(fs.readFileSync(xmlPath, "utf8")) : { passed: 0, failed: 0, skipped: 0 };
  const tally = `passed ${counts.passed}, failed ${counts.failed}, skipped ${counts.skipped}`;
  if (result.exitCode === 0) return { code: EXIT.pass, detail: tally };
  if (result.exitCode === 8) return { code: EXIT.fail, detail: `tests failed; ${tally}` };
  return { code: EXIT.fail, detail: `run did not complete (${errorCode(result.stdout)})` };
}

function cliResult(result) {
  if (result.exitCode === 0) return { code: EXIT.pass, detail: "" };
  return { code: EXIT.fail, detail: `run did not complete (${errorCode(result.stdout)})` };
}

/**
 * Runs one gate. `cli(args)` returns `{ exitCode, stdout }`; `fs` provides
 * existsSync, readFileSync, readdirSync, statSync, mkdirSync and rmSync.
 * Returns `{ code, detail }` with code 0 pass, 1 fail, 3 not run.
 */
export function runGate(gate, { cli, fs, root = ROOT, run = realRun }) {
  const p = paths(root);
  if (gate === "coverage") {
    const { ok, detail } = checkCoverage(fs, p);
    return { code: ok ? EXIT.pass : EXIT.fail, detail };
  }
  fs.mkdirSync(p.out, { recursive: true });
  const open = editorOpen(cli, p);
  if (gate === "compile") {
    if (open) return cliResult(cli(["recompile", "--project-path", p.project, "--timeout", "600", ...COMMON]));
    const result = cliResult(cli([...gateArgs(gate, p), ...COMMON]));
    const log = fs.existsSync(p.compileLog) ? fs.readFileSync(p.compileLog, "utf8") : "";
    const errors = log.split("\n").filter((line) => /error CS\d+/.test(line));
    if (errors.length > 0) return { code: EXIT.fail, detail: `${errors.length} compiler error(s): ${errors[0].trim()}` };
    return result;
  }
  if (open) return { code: EXIT.notRun, detail: OPEN_EDITOR_MESSAGE };
  if (gate === "smoke") return runSmoke({ cli, fs, root, run });
  if (gate === "test:edit") fs.rmSync(p.coverage, { recursive: true, force: true });
  const result = cli([...gateArgs(gate, p), ...COMMON]);
  if (gate === "test:edit") return testResult(result, fs, p.editModeXml);
  if (gate === "test:play") return testResult(result, fs, p.playModeXml);
  const built = cliResult(result);
  if (built.code === EXIT.pass && !fs.existsSync(p.app)) return { code: EXIT.fail, detail: `${p.app} was not produced` };
  return built;
}

/** One summary line per gate (section 3.4.4). */
export function summary(gate, { code, detail }, seconds) {
  const verdict = code === EXIT.pass ? "PASS" : code === EXIT.notRun ? "NOT RUN" : "FAIL";
  return `${gate} ${verdict} ${seconds.toFixed(1)}s${detail ? ` ${detail}` : ""}`;
}

/** Runs the requested gates and returns the process exit code. */
export function main(argv, { cli, fs, root = ROOT, run = realRun, out = process.stdout, err = process.stderr, now = () => Date.now() }) {
  const [gate, ...rest] = argv;
  if (!GATES.includes(gate) || rest.length > 0) {
    err.write(`usage: node scripts/unity.mjs <${GATES.join("|")}>\n`);
    return EXIT.usage;
  }
  for (const name of gate === "verify" ? VERIFY_ORDER : [gate]) {
    const start = now();
    const result = runGate(name, { cli, fs, root, run });
    out.write(`${summary(name, result, (now() - start) / 1000)}\n`);
    if (result.code !== EXIT.pass) return result.code;
  }
  return EXIT.pass;
}

/* node:coverage disable */
/** The real Unity CLI: ~/.unity/bin/unity, or `unity` on PATH. */
export function realCli(args) {
  const local = join(homedir(), ".unity", "bin", "unity");
  const result = spawnSync(existsSync(local) ? local : "unity", args, { encoding: "utf8", stdio: ["ignore", "pipe", "inherit"], maxBuffer: 64 * 1024 * 1024 });
  return { exitCode: result.status ?? 1, stdout: result.stdout ?? "" };
}

/** Runs a program to completion, killing it after `timeoutMs`. */
export function realRun(command, args, { timeoutMs }) {
  const result = spawnSync(command, args, { stdio: "ignore", timeout: timeoutMs, killSignal: "SIGKILL" });
  return { exitCode: result.status ?? 1, timedOut: result.error?.code === "ETIMEDOUT" };
}

if (import.meta.url === pathToFileURL(process.argv[1] ?? "").href) {
  process.exitCode = main(process.argv.slice(2), {
    cli: realCli,
    fs: { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync },
  });
}
/* node:coverage enable */
