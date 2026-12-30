#!/usr/bin/env node
/*
 * Directory lock (docs/standards/repository-layout.md). Fails when a
 * top-level directory is neither a configured package nor a fixed tooling
 * directory, when a configured package directory is missing or has no
 * README.md, and when a Unity package breaks its contract: a pinned editor
 * version and compiler warnings treated as errors.
 */
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";
import { loadConfig, ROOT } from "./lib/config.mjs";
import { listRepoFiles } from "./lib/repo-files.mjs";

/** Top-level directories that are tooling, not packages. */
export const FIXED_DIRECTORIES = ["docs", "scripts", ".claude", ".github", ".githooks", ".vscode"];

/** Files every Unity package holds (docs/standards/definition-of-done.md). */
export const UNITY_VERSION_FILE = "ProjectSettings/ProjectVersion.txt";
export const UNITY_COMPILER_FILE = "Assets/Scripts/Core/csc.rsp";

/** Top-level directories that hold at least one listed file. */
export function topLevelDirectories(paths) {
  return [...new Set(paths.filter((path) => path.includes("/")).map((path) => path.split("/")[0]))].sort();
}

/** Layout problems for the configured packages and the repository's top-level directories. */
export function layoutProblems(config, directories) {
  const allowed = new Set([...FIXED_DIRECTORIES, ...config.packages]);
  const problems = directories
    .filter((name) => !allowed.has(name))
    .map((name) => `${name}/ is not a configured package. Add it to blueprint.config.json "packages" with a spec, or remove it.`);
  for (const name of config.packages) {
    if (!directories.includes(name)) problems.push(`${name}/ is configured but missing. Remove it from blueprint.config.json "packages".`);
  }
  return problems;
}

/**
 * Contract problems for one package. `read` returns a file's text relative to
 * the package, or null when the file does not exist. A package is a Unity
 * package when it holds ProjectSettings/.
 */
export function contractProblems(name, read, isUnity) {
  const problems = [];
  if (read("README.md") === null) problems.push(`${name}/README.md is missing. A package's README is its standard.`);
  if (!isUnity) return problems;
  const version = read(UNITY_VERSION_FILE);
  if (version === null || !/^m_EditorVersion: \S+/m.test(version)) {
    problems.push(`${name}/${UNITY_VERSION_FILE} must pin the editor version (m_EditorVersion).`);
  }
  const compiler = read(UNITY_COMPILER_FILE);
  if (compiler === null || !/^-warnaserror\+$/m.test(compiler)) {
    problems.push(`${name}/${UNITY_COMPILER_FILE} must contain the line -warnaserror+.`);
  }
  return problems;
}

export function main(root = ROOT, out = process.stdout, err = process.stderr) {
  const config = loadConfig(root);
  const problems = layoutProblems(config, topLevelDirectories(listRepoFiles(root)));
  for (const name of config.packages) {
    if (!existsSync(join(root, name))) continue;
    const read = (file) => (existsSync(join(root, name, file)) ? readFileSync(join(root, name, file), "utf8") : null);
    problems.push(...contractProblems(name, read, existsSync(join(root, name, "ProjectSettings"))));
  }
  for (const problem of problems) err.write(`${problem}\n`);
  if (problems.length > 0) {
    err.write(`check-layout: ${problems.length} problem(s). See docs/standards/repository-layout.md.\n`);
    return 1;
  }
  out.write("check-layout: ok\n");
  return 0;
}

/* node:coverage disable */
if (import.meta.url === pathToFileURL(process.argv[1] ?? "").href) process.exitCode = main();
/* node:coverage enable */
