import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, it } from "node:test";
import { checkFiles, compileStyle, findEmoji, findStyleIssues, isText, main, proseLines } from "../check-docs.mjs";
import { ROOT } from "../lib/config.mjs";
import { sink, tempRepo } from "./helpers.mjs";

const style = compileStyle(JSON.parse(readFileSync(join(ROOT, "scripts", "doc-style.json"), "utf8")));
const EMOJI = String.fromCodePoint(0x1f600);
const EM_DASH = String.fromCodePoint(0x2014);

describe("findEmoji", () => {
  it("reports the line and code point", () => {
    assert.deepEqual(findEmoji(`plain\nsmile ${EMOJI}`), [{ line: 2, message: "emoji U+1F600 is not allowed" }]);
    assert.deepEqual(findEmoji("plain text"), []);
  });
});

describe("proseLines", () => {
  it("blanks fenced blocks and removes code spans", () => {
    assert.deepEqual(proseLines("a `b` c\n```\ninside\n```\nd"), ["a  c", "", "", "", "d"]);
  });
});

describe("findStyleIssues", () => {
  it("flags banned phrases as whole words, case-insensitively", () => {
    assert.deepEqual(findStyleIssues("We Considered two stores.", style), [
      { line: 1, message: "'we considered' is not declarative writing" },
    ]);
    assert.deepEqual(findStyleIssues("The seamlessly named thing.", style), []);
  });

  it("flags banned characters with advice", () => {
    assert.equal(findStyleIssues(`one ${EM_DASH} two`, style)[0].message.startsWith("em dash"), true);
  });

  it("flags question marks only when asked, and never in code spans", () => {
    assert.deepEqual(findStyleIssues("Does it block?", style), []);
    assert.equal(findStyleIssues("Does it block?", style, true)[0].message.startsWith("question mark"), true);
    assert.deepEqual(findStyleIssues("Returns `ZoneId?` when nothing is hit.", style, true), []);
  });

  it("flags hedging words", () => {
    assert.deepEqual(findStyleIssues("The bin might move.", style), [{ line: 1, message: "'might' is not declarative writing" }]);
  });

  it("ignores quoted code", () => {
    assert.deepEqual(findStyleIssues("Never write `trade-off` in a spec.", style), []);
  });
});

describe("checkFiles", () => {
  it("checks text files, applies style only to Markdown and skips unreadable files", () => {
    const files = { "a.md": "a trade-off", "b.cs": `/* ${EMOJI} */`, "c.png": EMOJI, "d.md": "gone" };
    const read = (path) => {
      if (path === "d.md") throw new Error("deleted");
      return files[path];
    };
    assert.deepEqual(checkFiles(Object.keys(files), read, style), [
      "a.md:1 'trade-off' is not declarative writing",
      "b.cs:1 emoji U+1F600 is not allowed",
    ]);
  });

  it("rejects question marks in specs only", () => {
    const read = () => "Is this decided?";
    assert.deepEqual(checkFiles(["docs/specs/01-a.md", "docs/standards/b.md"], read, style), [
      "docs/specs/01-a.md:1 question mark in a spec; state the decision instead",
    ]);
  });

  it("skips exempt files", () => {
    const read = () => "a trade-off";
    assert.deepEqual(checkFiles(["docs/initial-spec.md", "docs/a.md"], read, style, ["docs/initial-spec.md"]), [
      "docs/a.md:1 'trade-off' is not declarative writing",
    ]);
  });

  it("treats git hooks and C# sources as text", () => {
    assert.equal(isText(".githooks/pre-commit"), true);
    assert.equal(isText("game/Assets/Scripts/Core/HairZone.cs"), true);
    assert.equal(isText("image.png"), false);
  });
});

describe("main", () => {
  const styleFile = readFileSync(join(ROOT, "scripts", "doc-style.json"), "utf8");

  it("passes a clean repository", () => {
    const root = tempRepo({ "scripts/doc-style.json": styleFile, "docs/a.md": "# Title\n\nThe system stores orders." });
    const out = sink();
    assert.equal(main(root, out, sink()), 0);
    assert.equal(out.text(), "check-docs: ok\n");
  });

  it("honors the exempt list in the style file", () => {
    const exemptStyle = JSON.stringify({ ...JSON.parse(styleFile), exempt: ["docs/source.md"] });
    const root = tempRepo({ "scripts/doc-style.json": exemptStyle, "docs/source.md": "Pros and cons follow." });
    assert.equal(main(root, sink(), sink()), 0);
  });

  it("fails and lists problems", () => {
    const root = tempRepo({ "scripts/doc-style.json": styleFile, "docs/a.md": "Pros and cons follow." });
    const err = sink();
    assert.equal(main(root, sink(), err), 1);
    assert.match(err.text(), /docs\/a\.md:1 'pros and cons'/);
  });
});
