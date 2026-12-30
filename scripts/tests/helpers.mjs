/* Shared fixtures for the root script tests. */
import { mkdirSync, mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";

export const VALID_CONFIG = {
  projectName: "Golden",
  projectSlug: "golden",
  github: { repository: null, branch: "main" },
  packages: ["game"],
};

/** A throwaway repository root holding the given files (path to text or object). */
export function tempRepo(files = {}) {
  const root = mkdtempSync(join(tmpdir(), "golden-test-"));
  const all = { "blueprint.config.json": VALID_CONFIG, ...files };
  for (const [path, content] of Object.entries(all)) {
    mkdirSync(dirname(join(root, path)), { recursive: true });
    writeFileSync(join(root, path), typeof content === "string" ? content : `${JSON.stringify(content, null, 2)}\n`);
  }
  return root;
}

/** A writable stream stand-in that keeps what was written. */
export function sink() {
  const chunks = [];
  return { write: (chunk) => chunks.push(String(chunk)), text: () => chunks.join("") };
}
