import assert from "node:assert/strict";
import { describe, it } from "node:test";
import { contractProblems, layoutProblems, main, topLevelDirectories } from "../check-layout.mjs";
import { sink, tempRepo, VALID_CONFIG } from "./helpers.mjs";

const README = "# Package\n";
const VERSION = "m_EditorVersion: 6000.3.1f1\nm_EditorVersionWithRevision: 6000.3.1f1 (abc)\n";
const COMPILER = "-warnaserror+\n";
const reader = (files) => (path) => files[path] ?? null;

describe("topLevelDirectories", () => {
  it("lists directories that hold files", () => {
    assert.deepEqual(topLevelDirectories(["README.md", "docs/a.md", "game/Assets/x.cs", "docs/b.md"]), ["docs", "game"]);
  });
});

describe("layoutProblems", () => {
  it("rejects unknown directories and missing packages", () => {
    const problems = layoutProblems(VALID_CONFIG, ["docs", "scripts", "tools"]);
    assert.equal(problems.length, 2);
    assert.match(problems[0], /^tools\/ is not a configured package/);
    assert.match(problems[1], /^game\/ is configured but missing/);
  });

  it("accepts the configured layout", () => {
    assert.deepEqual(layoutProblems(VALID_CONFIG, ["docs", "game", "scripts", ".claude", ".github"]), []);
  });
});

describe("contractProblems", () => {
  it("requires a README in every package", () => {
    assert.deepEqual(contractProblems("tools", reader({}), false), ["tools/README.md is missing. A package's README is its standard."]);
    assert.deepEqual(contractProblems("tools", reader({ "README.md": README }), false), []);
  });

  it("requires a pinned editor version and warnings as errors in a Unity package", () => {
    const problems = contractProblems("game", reader({ "README.md": README, "ProjectSettings/ProjectVersion.txt": "x", "Assets/Scripts/Core/csc.rsp": "-nowarn:1" }), true);
    assert.deepEqual(problems, [
      "game/ProjectSettings/ProjectVersion.txt must pin the editor version (m_EditorVersion).",
      "game/Assets/Scripts/Core/csc.rsp must contain the line -warnaserror+.",
    ]);
    assert.equal(contractProblems("game", reader({ "README.md": README }), true).length, 2);
  });

  it("accepts a complete Unity package", () => {
    const files = { "README.md": README, "ProjectSettings/ProjectVersion.txt": VERSION, "Assets/Scripts/Core/csc.rsp": COMPILER };
    assert.deepEqual(contractProblems("game", reader(files), true), []);
  });
});

describe("main", () => {
  it("passes a configured Unity package", () => {
    const root = tempRepo({
      "game/README.md": README,
      "game/ProjectSettings/ProjectVersion.txt": VERSION,
      "game/Assets/Scripts/Core/csc.rsp": COMPILER,
    });
    const out = sink();
    assert.equal(main(root, out, sink()), 0);
    assert.equal(out.text(), "check-layout: ok\n");
  });

  it("fails on an unlisted directory and a broken contract", () => {
    const root = tempRepo({ "game/ProjectSettings/ProjectVersion.txt": "x", "tools/x.cs": "" });
    const err = sink();
    assert.equal(main(root, sink(), err), 1);
    assert.match(err.text(), /tools\/ is not a configured package/);
    assert.match(err.text(), /game\/README\.md is missing/);
  });

  it("skips a configured package not created yet beyond reporting it", () => {
    const root = tempRepo({ "blueprint.config.json": { ...VALID_CONFIG, packages: ["game"] }, "docs/a.md": "a" });
    const err = sink();
    assert.equal(main(root, sink(), err), 1);
    assert.match(err.text(), /game\/ is configured but missing/);
  });
});
