import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, it } from "node:test";
import { loadConfig, validateConfig, writeConfig } from "../lib/config.mjs";
import { tempRepo, VALID_CONFIG } from "./helpers.mjs";

describe("validateConfig", () => {
  it("accepts the valid fixture and the committed config", () => {
    assert.deepEqual(validateConfig(VALID_CONFIG), []);
    assert.deepEqual(validateConfig(loadConfig()), []);
  });

  it("rejects a non-object", () => {
    assert.deepEqual(validateConfig([]), ["The config must be a JSON object."]);
  });

  it("names every bad field", () => {
    const errors = validateConfig({
      projectName: "golden",
      projectSlug: "Golden",
      github: { repository: "no-slash", branch: "" },
      packages: ["Game", "game", "game"],
    });
    assert.equal(errors.length, 6);
  });

  it("requires github and packages", () => {
    const errors = validateConfig({ projectName: "Golden", projectSlug: "golden" });
    assert.ok(errors.some((error) => error.startsWith("github.branch must be")));
    assert.ok(errors.some((error) => error.startsWith("packages must be")));
  });
});

describe("loadConfig and writeConfig", () => {
  it("round-trips a config", () => {
    const root = tempRepo();
    writeConfig({ ...VALID_CONFIG, projectName: "Other" }, root);
    assert.equal(loadConfig(root).projectName, "Other");
    assert.ok(readFileSync(join(root, "blueprint.config.json"), "utf8").endsWith("}\n"));
  });

  it("throws with the problems listed", () => {
    const root = tempRepo({ "blueprint.config.json": { ...VALID_CONFIG, projectName: "x" } });
    assert.throws(() => loadConfig(root), /projectName must be PascalCase/);
  });
});
