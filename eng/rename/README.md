# Old-name guards

The old-name guards (D079.11) fail a build that still uses a name the Runic Artifex rename replaced. They ship in
`buildTransitive/RunicArtifex.CommandLine.RenamedNames.targets` of `RunicArtifex.CommandLine`, which
`buildTransitive/RunicArtifex.CommandLine.targets` imports, so every Command Line package's consumer gets them, through
1.0.x, and are removed in 2.0.

| Kind | Reported when | Code |
| --- | --- | --- |
| `packages` | an old package ID is in the package graph: a `PackageReference`, or a package NuGet resolved (`PackageDependencies` after `ResolvePackageAssets`) | `RAXCLI7001` |
| `msbuild` | the project, its imports or the command line sets an old public property or item | `RAXCLI7002` |
| `environment` | an old environment variable is set, and its new name is not | `RAXCLI7003` |

Each name is reported once, and the message names the new name; a package error also names `rax migrate`. The codes
are in [the diagnostics reference](../../docs/guides/command-line/diagnostics.md#build-targets).
0.15 listed no name. 0.16, the rename release, lists the four old package IDs. 0.17 also lists the three environment
variables that 0.16 renamed, `RUNIC_COMMANDLINE_OUTPUT`, `_NO_INPUT` and `_DEBUG` (D099.4), for one minor <!-- rax-rename: keep -->
(D079.25). Command Line had no public build property or item at 0.15, so that list stays empty.

A variable set beside its new name is not reported: a launcher that serves releases of both names sets both, and the
new one applies. An empty value counts as unset.

### At run time

With `family.environmentSource`, the generator also writes the environment list as C#,
[`RenamedEnvironmentVariables.g.cs`](../../packages/dotnet/RunicArtifex.CommandLine/Application/RenamedEnvironmentVariables.g.cs),
so the build and `CommandApp` use one list. While a listed former name is set and its new name is not, `CommandApp`
fails an invocation before its options are bound: fault `RAXCLI7003`, exit code 2 (validation), in human or JSON
output, naming the variables and never their values. Help, version, completion and parse errors never reach a command
and are not checked; neither are explicit `ParseSettings` without an environment reader.
`CommandLineHostingAdapter` reads only the variables its host captured, never the process environment, so it reports
nothing; a host that captures a former name reports it itself.

## Changing the list

Edit [`old-names.json`](old-names.json), then regenerate and run the tests:

```sh
bun eng/rename/old-names.mjs           # or node
bun test eng/rename/old-names.test.mjs # the guard files match their inputs (CI's workflows job)
dotnet run --project tests/dotnet/RunicArtifex.CommandLine.Tests -c Release -- --treenode-filter "/*/*/OldNameGuardsTests/*"
```

`OldNameGuardsTests` runs a guard file generated from a test-only list,
[`tests/dotnet/RunicArtifex.CommandLine.Tests/OldNameGuards/old-names.json`](../../tests/dotnet/RunicArtifex.CommandLine.Tests/OldNameGuards/old-names.json),
in MSBuild, so the managed suites need no JavaScript runtime. Regenerate it with
`bun eng/rename/old-names.mjs --input tests/dotnet/RunicArtifex.CommandLine.Tests/OldNameGuards/old-names.json` after changing
the script.

The input, version 1:

```jsonc
{
  "version": 1,
  "family": {
    "token": "RaxCommandLine",         // prefix of the private items and the guard targets
    "buildName": "Runic Artifex Command Line", // "The Runic Artifex Command Line build property X is renamed to Y."
    "helpLinkBase": "$(RaxDiagnosticsHelpLinkBase)", // buildTransitive/RunicArtifex.CommandLine.props, at the release tag
    "diagnostics": { "packages": "RAXCLI7001", "msbuild": "RAXCLI7002", "environment": "RAXCLI7003" },
    "skipCondition": "…",                // WPF's temporary markup project reports nothing
    "root": "../..",                     // the repository root, relative to this file; outputs are relative to it
    "outputs": [ "packages/dotnet/RunicArtifex.CommandLine/buildTransitive/RunicArtifex.CommandLine.RenamedNames.targets" ],
    // optional: the environment list as C#, an internal class with FindSet(read) for the run-time check
    "environmentSource": { "path": "…/RenamedEnvironmentVariables.g.cs", "namespace": "RunicArtifex.CommandLine",
                           "class": "RenamedEnvironmentVariables" }
  },
  // The entries take the shape of the rename plan's rax-map.json names: old, new and (msbuild) kind.
  "packages":    [ { "old": "Runic.CommandLine", "new": "RunicArtifex.CommandLine" } ], // rax-rename: keep
  "msbuild":     [ { "old": "RunicCommandLineExample", "new": "RaxCommandLineExample", "kind": "property" }, // rax-rename: keep
                   { "old": "RunicCommandLineItem", "new": "RaxCommandLineItem", "kind": "item", // rax-rename: keep
                     "whenNewUnset": false,      // true: stays quiet when the project also sets the new name
                     "note": "…" } ],            // optional: a comment above the item
  "environment": [ { "old": "RUNIC_COMMANDLINE_X", "new": "RAX_COMMANDLINE_X" } ] // rax-rename: keep
}
```

Package IDs compare without case. A family may list the old IDs of another family's packages that its own packages
cannot work beside.

`old-names.mjs` is a copy of sdk's `packages/dotnet/RunicArtifex.Application.Views/rename/old-names.mjs`; Translations
has the same copy. Each repository's family settings are in its input, so the copies stay identical: change the script in
sdk first, then copy it here.
