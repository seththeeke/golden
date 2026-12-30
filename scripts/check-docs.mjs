#!/usr/bin/env node
/*
 * Repo-wide writing check (docs/standards/writing.md), run by `npm run check`
 * and the pre-commit hook. It fails on any emoji in a text file, and on the
 * phrases and characters in scripts/doc-style.json in Markdown prose. Code
 * spans and fenced blocks are skipped, so a document can quote a phrase.
 * Files listed in the style file's "exempt" list are source material in the
 * owner's own voice (docs/initial-spec.md) and are not checked.
 */
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";
import { ROOT } from "./lib/config.mjs";
import { listRepoFiles } from "./lib/repo-files.mjs";

export const TEXT_EXTENSIONS = [
  ".md", ".mdc", ".js", ".mjs", ".cjs", ".json", ".yml", ".yaml", ".txt", ".py", ".sh",
  ".cs", ".asmdef", ".asmref", ".rsp", ".uxml", ".uss", ".inputactions", ".shader", ".hlsl",
];

/* Emoji_Presentation covers characters that render as emoji by default; U+FE0F forces emoji rendering of the rest. */
const EMOJI_PATTERN = /[\p{Emoji_Presentation}\u{FE0F}]/u;

export function isText(path) {
  return TEXT_EXTENSIONS.some((extension) => path.endsWith(extension)) || path.startsWith(".githooks/");
}

/** One finding per line of `text` that contains an emoji. */
export function findEmoji(text) {
  const findings = [];
  text.split("\n").forEach((line, index) => {
    const match = EMOJI_PATTERN.exec(line);
    if (match) {
      const codePoint = match[0].codePointAt(0).toString(16).toUpperCase();
      findings.push({ line: index + 1, message: `emoji U+${codePoint} is not allowed` });
    }
  });
  return findings;
}

/** The Markdown's lines with fenced blocks blanked and inline code spans removed. */
export function proseLines(markdown) {
  let fenced = false;
  return markdown.split("\n").map((line) => {
    if (/^\s*(```|~~~)/.test(line)) {
      fenced = !fenced;
      return "";
    }
    return fenced ? "" : line.replace(/`[^`]*`/g, "");
  });
}

const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");

/** Builds the matchers for one style file: phrases match whole words, case-insensitively. */
export function compileStyle(style) {
  return {
    phrases: style.phrases.map((phrase) => ({
      phrase,
      pattern: new RegExp(`(^|[^\\p{L}])${escapeRegExp(phrase)}($|[^\\p{L}])`, "iu"),
    })),
    characters: Object.entries(style.characters),
  };
}

/** Specs state decisions, so their prose holds no question marks; code spans (`ZoneId?`) are not prose. */
export const NO_QUESTIONS_PREFIX = "docs/specs/";

/** One finding per banned phrase or character in the Markdown's prose, plus question marks when `noQuestions` is set. */
export function findStyleIssues(markdown, compiled, noQuestions = false) {
  const findings = [];
  proseLines(markdown).forEach((line, index) => {
    if (noQuestions && line.includes("?")) findings.push({ line: index + 1, message: "question mark in a spec; state the decision instead" });
    for (const { phrase, pattern } of compiled.phrases) {
      if (pattern.test(line)) findings.push({ line: index + 1, message: `'${phrase}' is not declarative writing` });
    }
    for (const [character, advice] of compiled.characters) {
      if (line.includes(character)) findings.push({ line: index + 1, message: advice });
    }
  });
  return findings;
}

/** Every finding across the given files, as `path:line message` strings. */
export function checkFiles(paths, read, compiled, exempt = []) {
  const problems = [];
  for (const path of paths.filter((candidate) => isText(candidate) && !exempt.includes(candidate))) {
    let text;
    try {
      text = read(path);
    } catch {
      continue;
    }
    const findings = [...findEmoji(text), ...(/\.mdc?$/.test(path) ? findStyleIssues(text, compiled, path.startsWith(NO_QUESTIONS_PREFIX)) : [])];
    for (const finding of findings) problems.push(`${path}:${finding.line} ${finding.message}`);
  }
  return problems;
}

export function main(root = ROOT, out = process.stdout, err = process.stderr) {
  const style = JSON.parse(readFileSync(join(root, "scripts", "doc-style.json"), "utf8"));
  const problems = checkFiles(listRepoFiles(root), (path) => readFileSync(join(root, path), "utf8"), compileStyle(style), style.exempt ?? []);
  for (const problem of problems) err.write(`${problem}\n`);
  if (problems.length > 0) {
    err.write(`check-docs: ${problems.length} problem(s). See docs/standards/writing.md.\n`);
    return 1;
  }
  out.write("check-docs: ok\n");
  return 0;
}

/* node:coverage disable */
if (import.meta.url === pathToFileURL(process.argv[1] ?? "").href) process.exitCode = main();
/* node:coverage enable */
