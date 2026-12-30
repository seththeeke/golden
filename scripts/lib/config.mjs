/*
 * Loads and validates blueprint.config.json, the one file that names the
 * project, its repository and its packages. Every repo script reads it.
 */
import { readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

export const ROOT = dirname(dirname(dirname(fileURLToPath(import.meta.url))));
export const CONFIG_FILE = "blueprint.config.json";

const PATTERNS = {
  projectName: /^[A-Z][A-Za-z0-9]{1,30}$/,
  projectSlug: /^[a-z][a-z0-9-]{1,30}$/,
  repository: /^[A-Za-z0-9_.-]+\/[A-Za-z0-9_.-]+$/,
  packageName: /^[a-z][a-z0-9-]{1,30}$/,
};

const isObject = (value) => typeof value === "object" && value !== null && !Array.isArray(value);

/** Returns every problem with a parsed config; an empty list means it is valid. */
export function validateConfig(config) {
  const errors = [];
  const check = (ok, message) => {
    if (!ok) errors.push(message);
  };
  if (!isObject(config)) return ["The config must be a JSON object."];
  check(PATTERNS.projectName.test(String(config.projectName)), "projectName must be PascalCase letters and digits, for example Golden.");
  check(PATTERNS.projectSlug.test(String(config.projectSlug)), "projectSlug must be lowercase kebab case, for example golden.");
  const github = isObject(config.github) ? config.github : {};
  check(github.repository === null || PATTERNS.repository.test(String(github.repository)), "github.repository must be null or owner/name.");
  check(typeof github.branch === "string" && github.branch.length > 0, "github.branch must be a branch name.");
  const packages = Array.isArray(config.packages) ? config.packages : null;
  check(packages !== null, "packages must be a list of top-level package directories.");
  if (packages !== null) {
    for (const name of packages) check(PATTERNS.packageName.test(String(name)), `Package '${String(name)}' must be lowercase kebab case.`);
    check(new Set(packages).size === packages.length, "packages must not repeat a name.");
  }
  return errors;
}

/** Reads and validates the config; throws with every problem listed. */
export function loadConfig(root = ROOT) {
  const config = JSON.parse(readFileSync(join(root, CONFIG_FILE), "utf8"));
  const errors = validateConfig(config);
  if (errors.length > 0) throw new Error(`${CONFIG_FILE} is invalid:\n  ${errors.join("\n  ")}`);
  return config;
}

export function writeConfig(config, root = ROOT) {
  writeFileSync(join(root, CONFIG_FILE), `${JSON.stringify(config, null, 2)}\n`);
}
