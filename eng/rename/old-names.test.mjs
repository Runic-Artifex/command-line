// The old-name guards (D079.11): the guard files match their inputs, and the generator rejects invalid lists.
// tests/dotnet/RunicArtifex.CommandLine.Tests/OldNameGuardsTests.cs runs the generated files in MSBuild.
import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join, resolve } from "node:path";
import { generate, load, render } from "./old-names.mjs";

const root = resolve(import.meta.dir, "../..");
const shipped = join(root, "eng/rename/old-names.json");
const testOnly = join(root, "tests/dotnet/RunicArtifex.CommandLine.Tests/OldNameGuards/old-names.json");

test("the shipped guard files match eng/rename/old-names.json: the four old package IDs and the three variables", () => {
  expect(generate(shipped, { check: true })).toEqual([]);
  const { input, outputs, environmentSource } = load(shipped);
  expect(outputs).toEqual([join(root, "packages/dotnet/RunicArtifex.CommandLine/buildTransitive/RunicArtifex.CommandLine.RenamedNames.targets")]);
  // CommandApp reports the same variables at run time (RenamedEnvironment, D099.4).
  expect(environmentSource).toBe(join(root, "packages/dotnet/RunicArtifex.CommandLine/Application/RenamedEnvironmentVariables.g.cs"));
  // 0.16 renamed the packages and the variables; no build property or item was public at 0.15.
  expect(input.packages.map(p => `${p.old} -> ${p.new}`).sort()).toEqual(
    ["", ".Processes", ".Spectre", ".Testing"].map(s => `Runic.CommandLine${s} -> RunicArtifex.CommandLine${s}`));  // rax-rename: keep
  expect(input.environment.map(e => `${e.old} -> ${e.new}`)).toEqual(
    ["OUTPUT", "NO_INPUT", "DEBUG"].map(s => `RUNIC_COMMANDLINE_${s} -> RAX_COMMANDLINE_${s}`));  // rax-rename: keep
  expect(input.msbuild).toEqual([]);
  expect(input.family.diagnostics).toEqual({ packages: "RAXCLI7001", msbuild: "RAXCLI7002", environment: "RAXCLI7003" });
  expect(readFileSync(join(root, "packages/dotnet/RunicArtifex.CommandLine/buildTransitive/RunicArtifex.CommandLine.targets"), "utf8"))
    .toContain(`<Import Project="$(MSBuildThisFileDirectory)RunicArtifex.CommandLine.RenamedNames.targets" Condition="'$(_RaxCommandLineRenamedNamesImported)' != 'true'" />`);
});

test("the test-only guard file matches its list, which has every kind", () => {
  expect(generate(testOnly, { check: true })).toEqual([]);
  const { input } = load(testOnly);
  // It differs from the shipped input only in its lists and its paths, and writes no C# list.
  expect(input.family.environmentSource).toBeUndefined();
  expect({ ...input.family, root: undefined, input: undefined, outputs: undefined })
    .toEqual({ ...load(shipped).input.family, root: undefined, input: undefined, outputs: undefined, environmentSource: undefined });
  for (const list of ["packages", "msbuild", "environment"]) expect(input[list].length).toBeGreaterThan(0);
});

test("the generator rejects an invalid list", () => {
  const input = load(shipped).input;
  const withLists = lists => ({ ...input, ...lists });
  expect(() => render(withLists({ msbuild: [{ old: "RunicA", new: "RaxA", kind: "metadata" }] }))).toThrow(/kind "metadata"/);  // rax-rename: keep
  expect(() => render(withLists({ packages: [{ old: "Runic.A", new: "Runic.A" }] }))).toThrow(/renamed to itself/);  // rax-rename: keep
  expect(() => render(withLists({ environment: [{ old: "RUNIC_A", new: "RAX_A" }, { old: "runic_a", new: "RAX_B" }] }))).toThrow(/listed twice/);  // rax-rename: keep
  expect(() => render(withLists({ packages: [{ old: "Runic.A\" Condition=\"true", new: "RunicArtifex.A" }] }))).toThrow(/valid package ID/);  // rax-rename: keep
  expect(() => render({ ...input, environment: undefined })).toThrow(/no "environment" list/);
});
