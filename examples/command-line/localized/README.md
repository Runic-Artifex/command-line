# Localized CLI

This example uses the independently versioned Runic Artifex Translations
packages `RunicArtifex.Translations` and `RunicArtifex.Translations.Build` at
`0.17.0` (`Directory.Packages.props`). The core CLI has no Translations
dependency. The CLI source projects provide the candidate APIs being
demonstrated; Translations comes from NuGet, with no sibling source refs. The
Build package generates an immutable catalog from `translations/rax.json` and
the maintained English/German RAMF2 sources during compilation.

From the repository's development shell:

```sh
dotnet build examples/command-line/localized/LocalizedCli.csproj -c Release
RCLI_EXAMPLE_CULTURE=en dotnet run --project examples/command-line/localized -c Release --no-build -- greet Ada
RCLI_EXAMPLE_CULTURE=de dotnet run --project examples/command-line/localized -c Release --no-build -- greet Ada
RCLI_EXAMPLE_CULTURE=de dotnet run --project examples/command-line/localized -c Release --no-build -- greet --help
RCLI_EXAMPLE_CULTURE=de dotnet run --project examples/command-line/localized -c Release --no-build -- greet --unknown --format=json
python3 examples/command-line/localized/verify.py --configuration Release
```

The greetings are `Hello Ada` and `Hallo Ada`. The final CLI invocation exits
with usage code `2`, uses German presentation text and retains `RAXCLI1001`,
`diagnostics.unknown-option`, the canonical `greet` path and `--unknown` argument.
The verification script asserts these contracts in both languages, plus JSON
protocol/payload identity and one-frame output.

`CommandApp.Culture` selects the invocation culture without changing process
culture. The example captures a Translations snapshot before running the CLI,
and its resolver maps CLI text keys (the `CommandTextKeys` constants) to
generated Translations keys. Translations generates encoded C# member names
for them, so this mapping is explicit.

The `RunicArtifex.Translations.CommandLine` package replaces the mapping: its
`TranslationCommandTextResolver` finds each key in your catalog by name, binds
the ordered arguments to named inputs and falls back to built-in English and
German framework text. Each release of it supports one released Command Line
minor and compiles the framework catalog from that `RunicArtifex.CommandLine`
package, so this example, which builds against the Command Line sources of the
next release, keeps the mapping. The
[Translations example](https://github.com/Runic-Artifex/translations/tree/main/examples/command-line/localized)
shows the package without any mapping. The
[framework text key table](../../../docs/guides/command-line/text-keys.md)
lists every key and its argument order.

A resolver returns null for an unknown key. Help uses literal `Description`
metadata as fallback and default English framework labels. Description keys are
metadata, never display text. JSON localizes messages and help payload text;
protocol IDs, codes, tokens, paths, payload identities and resource keys stay
stable. A custom help presenter can implement the context overload to honor
localization; existing implementations of the original overload keep working.
