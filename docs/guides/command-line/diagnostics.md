# Runic Artifex Command Line diagnostics

This page describes every diagnostic code that the Runic Artifex Command Line packages
and the source generator embedded in `RunicArtifex.CommandLine` report. Each code has
a section whose anchor is the lowercase code, such as `#raxcli9001`. Generator
help links and catalog validation messages open that section at the release
tag of the package you use, so the page always matches your version.

| Codes | Reported by | Where it appears |
|---|---|---|
| `RAXCLI0002`–`RAXCLI0030` | Catalog validation | `CommandCatalogValidationException` at startup or in tests |
| `RAXCLI1001`–`RAXCLI1021` | Parser and response files | Usage diagnostics (exit code 2) |
| `RAXCLI2002`–`RAXCLI2006` | Binding and validation | Usage diagnostics (exit code 2) |
| `RAXCLI4000`, `RAXCLI4001`, `RAXCLI5000` | Execution | Cancellation, unanswerable prompts and host faults |
| `RAXCLI6001`–`RAXCLI6011` | `RunicArtifex.CommandLine.Processes` | Process faults returned to the command |
| `RAXCLI7001`–`RAXCLI7004` | Build targets of `RunicArtifex.CommandLine` | Build errors (old-name guards, compiler version) |
| `RAXCLI9001`–`RAXCLI9047` | Source generator | Compiler errors and warnings |

Parse and binding diagnostics are written for the people who run your
application, so their output carries no link to this page. Their codes, kinds
and arguments are stable; see the
[grammar](../../../specs/command-line/grammar.md) and
[protocol](../../../specs/command-line/protocol/README.md) specifications.

Codes are for programs. JSON output carries the code of every fault and
diagnostic; human output writes each one as its message alone, and shows a code
only on the `Help for` line of a [help link](#help-links). A usage error (exit
code 2) in human output ends with the usage line of its command and the help
command to run:

```text
The binding argument is missing.
Usage: storyline bind <world> <binding> [options]
Run "storyline bind --help" for more information.
```

Both lines are localizable (`help.usage`, `hints.usage`; see
[text keys](text-keys.md)). They are written by `CommandApp`, its hosting
adapter and their default outcome sink; an application that writes usage errors
itself, through `PresentFrameworkRequest`, the command's `humanOutput` or its
own outcome sink, writes its own text.

`RAXCLI8000` through `RAXCLI8999` are reserved for applications and are never
emitted by this library or its generator. An application documents its own
codes and can link a fault or diagnostic to that documentation with
`HelpUri`; see [Help links](#help-links).

A diagnostic code in a `rax.commandline/1` response is always `RAXCLI` and four
digits, so an application reports its own diagnostics in that range; a fault
code may use any prefix. The Runic Artifex tools share the range in blocks of one
hundred:

| Codes | Application |
|---|---|
| `RAXCLI8100`–`RAXCLI8199` | `dotnet rax` (Runic Artifex SDK) |
| `RAXCLI8200`–`RAXCLI8299` | `rax-translations` (Runic Artifex Translations) |
| `RAXCLI8300`–`RAXCLI8399` | `rax-create` (SDK) |

The rest of the range, `RAXCLI8000`–`RAXCLI8099` and `RAXCLI8400`–`RAXCLI8999`, is free
for any application. An application never uses codes outside `RAXCLI8000`–`RAXCLI8999`:
the other `RAXCLI` codes belong to this library and its generator.

## Help links

`CommandFault.HelpUri` and `CommandDiagnostic.HelpUri` take an absolute `https`
link to the documentation of the code:

```csharp
return CommandOutcome.Failure<Report>(
    CommandExitCategory.CommandFailure,
    new CommandFault("RAXAS1001", "The archive could not be read.")
    {
        HelpUri = new Uri("https://docs.example.com/errors#raxas1001"),
    });
```

JSON output adds a `helpUri` member to the fault or diagnostic, and human
output writes a line after it:

```text
The archive could not be read.
Help for RAXAS1001: https://docs.example.com/errors#raxas1001
```

Messages, details and arguments are still redacted when they contain URLs,
paths or other technical content; only the help link is exempt. Use a fixed
documentation address, never one built from user input.

## Catalog validation

`CommandCatalogBuilder.Build()`, `GeneratedCommandCatalog.Create()` and
`CommandCatalog.Combine()` throw `CommandCatalogValidationException` when a
definition is invalid. Its message lists each issue with its code, the command
path and a link to its section here; `Issues` holds all of them. The generator
reports most of these mistakes at build time (`RAXCLI9xxx`), so these codes
mostly appear with hand-written catalogs.

### RAXCLI0002

Invalid command name or alias. Each space-separated segment of a command name,
and each alias, must start with a lowercase ASCII letter and contain only
lowercase letters, digits and hyphens. `help`, `version`, `output` and `root`
are reserved: the JSON envelope's `command` value is `root` for root-level
responses and `help` or `version` for framework responses (see the
[protocol](../../../specs/command-line/protocol/README.md#reserved-command-values)).
A display spelling (`CommandBuilder.Spelling`, `[Command(Spelling = ...)]`)
must start with an ASCII letter and contain only ASCII letters, digits and
hyphens, and may not be one of the reserved words in any case.

### RAXCLI0003

Empty description key. A `DescriptionKey` on a command, option or argument, and
a `CommandHelp.LongDescriptionKey` on a command or group, is either omitted
(`null`) or a nonempty localization key.

### RAXCLI0004

Duplicate command spelling. A command name, alias or display spelling is
registered more than once in a command group, or in two catalogs passed to
`CommandCatalog.Combine`. Under `CommandCatalogBuilder.CaseInsensitive`,
spellings that differ only by case, such as `status` and `STATUS`, are the same.
Rename one of the commands or remove the alias.

### RAXCLI0005

Invalid option ID. An option ID is the stable identity that bindings,
`Requires` and `ConflictsWith` use. It must start with a lowercase ASCII letter
and contain only lowercase letters, digits and hyphens, such as `dry-run`.

### RAXCLI0006

Duplicate option ID. Two options of one command share an ID. Give each option
its own ID.

### RAXCLI0007

Invalid or reserved option spelling. Long options are `--name`, short options
are one ASCII letter such as `-v`, and slash aliases such as `/verbose` are
registered explicitly. `--help`, `-h` and `--version` are reserved, under
`CommandCatalogBuilder.CaseInsensitive` in any case (`-H`), and under the
`WindowsSlash` syntax so are `/help` and `/version`, including options such as
`--help` that the dialect writes that way.

### RAXCLI0008

Duplicate option spelling. One spelling, such as `-v`, names two options of a
command, possibly through an alias or a global option. Under the `WindowsSlash`
syntax two spellings that the dialect writes alike conflict too: `--n` and `-n`
are both `/n`, and `--verbose` and `/verbose` are both `/verbose`. Under
`CommandCatalogBuilder.CaseInsensitive`, `-n` and `-N` conflict. Remove one of
them.

### RAXCLI0009

Invalid repeat policy. The option's `CommandOptionRepeatPolicy` is not a defined
value.

### RAXCLI0010

Missing options binder. A hand-registered command needs a closed
`ICommandOptionsBinder` that turns the parsed invocation into its options.

### RAXCLI0011

Missing handler factory. A hand-registered command needs a closed handler
factory that creates the command's handler.

### RAXCLI0012

Missing result codec. A hand-registered command needs a closed
`ICommandResultCodec<T>` for its result type.

### RAXCLI0013

Invalid argument name or ID. Positional argument names and IDs follow the same
rule as option IDs: a lowercase ASCII letter followed by lowercase letters,
digits and hyphens.

### RAXCLI0014

Duplicate argument ID. Two positional arguments of one command share an ID.

### RAXCLI0015

Required argument after an optional argument. Positional arguments bind in
order, so a required argument cannot follow an optional one. Make the later
argument optional too, or move the required argument first. The generator
reports this as `RAXCLI9035`.

### RAXCLI0016

Multi-value argument is not last. An argument that accepts any number of values
consumes the remaining tokens, so it must be the final argument. The generator
reports this as `RAXCLI9020`.

### RAXCLI0017

Invalid result payload identity. A result codec's `PayloadType` must be
`<lower-name>/<positive-major>`, such as `sample.export-result/1`.

### RAXCLI0018

Unknown default command. The default command must name a registered
single-segment root command. The generator reports this as `RAXCLI9040`. A root
command selected with `CommandCatalogBuilder.RootCommand` or `[RootCommand]` has
no spelling, so it also cannot have aliases, a display spelling or subcommands.

### RAXCLI0019

Conflicting catalog definitions. Either a global option has the same ID as a
command's own option that does not match it, or more than one catalog passed to
`CommandCatalog.Combine` defines a default command. Keep one definition.

A command option with a global option's ID is that global option for its
command. It must have the same spelling, arity and aliases. Like every global
option it rejects a second occurrence (`CommandOptionRepeatPolicy.Error`) and is
neither required nor sensitive. An environment variable or choices that both
declare must be the same, and it may accept negative numbers only when the
global option does. A variable or choices that only one of them declares apply
to the command. For help and validation, each member of the command option's
`CommandHelp` that it sets wins (description, value name, path kind, bounds,
`Requires`, `ConflictsWith` and so on), and the global option's help fills in
the members it leaves unset.

For an option, the issue is located at the command and names the option ID and
both definitions, with the arity when it differs:

```text
RAXCLI0019 at 'c': Global option 'force' conflicts with the command-local option of the same ID:
the global option is --force with aliases [-F], the command-local option is --force with aliases [-f].
Use the same name, arity and aliases, or give the options different IDs.
```

Alias order does not matter. Give both definitions the same aliases, or rename
the command's option ID if it is a different option.

For one of the other settings, the issue names the first that differs, for
example `the command-local option is required, while a global option never is`.

### RAXCLI0020

Presenter type mismatch. A human presenter (`Present<T>`) or outcome presenter
(`PresentOutcome<T>`) registered for a command must take the command's result
type.

### RAXCLI0021

Invalid path or numeric validation metadata. `MustExist` needs a file or
directory path kind, `PathKind` must be a defined value, and `Minimum` and
`Maximum` must be finite with `Minimum` at most `Maximum`. The generator reports
these mistakes as `RAXCLI9036` and `RAXCLI9037`.

### RAXCLI0022

Invalid option relationship. `Requires` and `ConflictsWith` must name another
registered option of the same command by ID, such as `dry-run`, not by
spelling, not itself and not an argument. The generator reports this as
`RAXCLI9038` or `RAXCLI9039`.

### RAXCLI0023

Unresolved description key. `CommandTextContext.ValidateDescriptionKeys`
reports each `DescriptionKey`, and each command and group `LongDescriptionKey`,
that the text resolver does not resolve in the current culture; help then shows
the literal description or extended help. Add the key to your
text resources or correct its spelling. With `RAX_COMMANDLINE_DEBUG=1`,
`CommandApp` writes these issues as warnings when it shows help.

### RAXCLI0024

JSON output alias conflict. The alias declared with
`CommandCatalogBuilder.JsonOutputAlias`, such as `--json`, is spelled like the
catalog's output selector (`--format` unless `CommandCatalogBuilder.OutputSelector`
declares another) or one of the selector's hidden aliases, is also the name or
an alias of a command option, or catalogs combined with
`CommandCatalog.Combine` declare different aliases or the same alias with
different output shapes (`JsonOutputShape`). The alias is recognized
before any command option, so remove the option, or keep it and do not declare
the alias. Under the `WindowsSlash` syntax an option `/json` conflicts with the
alias `--json`, because the dialect writes both as `/json`. A slash alias such
as `/json` is recognized only by the `WindowsSlash` syntax, so a catalog that
declares one without `Syntax(CommandSyntaxDialect.WindowsSlash)` reports this
code too.

### RAXCLI0025

Completion option conflict. The option declared with
`CommandCatalogBuilder.CompletionOption`, such as `--completions`, is also the
name or an alias of a command option, is spelled like the output selector, one
of its hidden aliases or the JSON output alias, or catalogs combined with
`CommandCatalog.Combine` declare different completion options. The option is
recognized before the command line is parsed, so rename one of them.

### RAXCLI0026

Output selector conflict. A command option's name or alias is spelled like the
catalog's output selector or one of its hidden aliases, or catalogs combined
with `CommandCatalog.Combine` declare different output selectors (a different
name or different hidden aliases). The selector is `--format` unless
`CommandCatalogBuilder.OutputSelector` declares another, so an option named
`--format` conflicts by default. The selector is recognized before any command
option, so rename the option, or declare another selector, for example
`OutputSelector("--output")`. A catalog that declares no selector takes the
selector of the catalogs it is combined with.

### RAXCLI0027

Different command-line grammars. Catalogs combined with
`CommandCatalog.Combine` declare a different syntax dialect
(`CommandCatalogBuilder.Syntax`), case sensitivity
(`CommandCatalogBuilder.CaseInsensitive`) or help order
(`CommandCatalogBuilder.HelpOrder`). Each catalog's commands match by the rules
it was built with, so declare the same ones on every part, for example in a
shared configuration callback.

### RAXCLI0028

Invalid global option arity. A global option, declared with
`CommandCatalogBuilder.GlobalOption`, is a flag (`CommandArity.Zero`) or takes
exactly one value (`CommandArity.ExactlyOne`), because it may precede the
command path, where the parser cannot know how many values a later command
would leave it. The issue is located at `root`. Before 0.15, `GlobalOption`
threw an `ArgumentException` instead. Declare an option that takes several
values on each command that needs it.

### RAXCLI0029

Choices on a flag. A flag (`CommandArity.Zero`) binds no value, so the choices
in its `CommandHelp` could never apply. Remove them, or give the option one
value. The generator reports this as `RAXCLI9047`.

### RAXCLI0030

Environment fallback on an option that needs several values. An environment
variable binds exactly one value: it is never split. An option whose arity
requires two or more values could therefore never be satisfied from it. Remove
the variable, or lower the option's minimum to one.

## Parsing

The parser reports these codes as `parse` diagnostics with the stable `kind`
shown. They map to the usage exit category, exit code 2 by default.

### RAXCLI1001

`unknown-option`: the command has no option with this spelling. The diagnostic
suggests a close spelling when there is one.

### RAXCLI1002

`unknown-command`: no command matches the leading tokens. Its argument is the
token given where the command belongs, after any leading output or global
options, and is absent when no command was typed. The diagnostic suggests a
close command name when there is one.

### RAXCLI1003

`missing-option-value`: an option that takes a value is the last token, or is
followed by another option or `--`.

### RAXCLI1004

`unexpected-option-value`: a flag that takes no value was given one, as in
`--force=yes`.

### RAXCLI1005

`missing-argument`: a required positional argument is missing. Arguments bind
left to right, so the diagnostic names the first argument the given tokens do
not reach, as the usage line shows it: `copy a.txt` for
`copy <source> <destination>` reports "The <destination> argument is missing."
In JSON output, `arguments` holds that placeholder (`["<destination>"]`), and
`binding` holds the argument's stable ID (`"binding": "destination"`), which does
not change with the value name, the dialect or the culture. Scripts that read
which argument is missing read `binding`.

### RAXCLI1006

`unexpected-argument`: more positional tokens were given than the command
accepts.

### RAXCLI1007

`duplicate-option`: an option that accepts one occurrence was given more than
once.

### RAXCLI1008

`unsupported-short-bundle`: short options cannot be bundled; write `-a -b`
instead of `-ab`.

### RAXCLI1010

`invalid-output-mode`: the output selector (`--format`, or the one the catalog
declares with `CommandCatalogBuilder.OutputSelector`), one of its hidden aliases
or `RAX_COMMANDLINE_OUTPUT` names a value other than `human` or `json`,
compared case-insensitively. The diagnostic names the selector, also when a
hidden alias was given. The value itself is never echoed.

### RAXCLI1011

`transport-output-option-collision`: the output selector is also an option of
the matched command. Catalog validation already rejects such a catalog with
`RAXCLI0026`, so the parser reports this only for a catalog that bypassed it.
Rename the option or declare another selector.

### RAXCLI1012

`missing-required-option`: a required option was neither given nor supplied by
its environment variable.

### RAXCLI1013

`unexpected-root-help-argument`: root `help` or `--help` was followed by a token
it does not accept.

### RAXCLI1014

`invalid-environment-value`: the environment variable of a flag holds a value
other than `true`, `false`, `yes`, `no`, `1` or `0` (case-insensitive).

### RAXCLI1015

`invalid-choice`: the value is not one of the declared choices. The message
lists the choices unless the option is sensitive or the list is too long.

### RAXCLI1016

`conflicting-output-selector`: two different spellings that select the output
format were both given: the output selector (`--format`, or the one the
catalog declares), one of its hidden aliases, or the application's JSON output
alias, such as `--json`. Give one of them. The diagnostic names both spellings
and points at the later one. The same spelling given twice is `RAXCLI1007`, and
the JSON alias with a value, as in `--json=true`, is `RAXCLI1004`.

### RAXCLI1017

`response-file-unreadable`: a response file could not be read. It does not
exist, is a directory, cannot be opened, or its name is not a valid path. It
also covers expansion past its bounds: a file of more than 1 MiB, such as
`/dev/zero`, or more than 4 MiB or 65,536 arguments from all response files of
the command line together. A pipe, such as `@/dev/stdin`, is read like a file
within the same bounds. Only
applications that declare `CommandCatalogBuilder.ResponseFiles()` read
response files; see [response files](#response-files). The argument is the
file name as written after `@`, or only its last segment when it names a home
or temporary directory, which output would otherwise redact. The token index
is the command-line argument that named the first response file, also when a
nested file failed.

### RAXCLI1018

`response-file-invalid-utf8`: a response file is not valid UTF-8. Response
files are read as strict UTF-8, with or without a byte order mark; save the
file as UTF-8.

### RAXCLI1019

`response-file-unterminated-quote`: a response file ends inside a double
quote. Close the quote, or write a literal quote as `\"`.

### RAXCLI1020

`response-file-too-deep`: response files name each other more than 16 levels
deep. The argument is the reference that would open the seventeenth file.

### RAXCLI1021

`response-file-cycle`: a response file names itself, directly or through
other response files. The argument is the reference that closes the cycle.
Naming the same file twice, one after the other, is allowed.

### Response files

These codes appear only for an application whose catalog declares
`CommandCatalogBuilder.ResponseFiles()`. Arguments are expanded before
parsing, so a response file that fails is reported before any parse error,
except an invalid output selection given on the command line itself. Parse
diagnostics after a successful expansion count token indexes in the expanded
arguments.

## Binding and validation

Binding converts parsed values and applies declared validation. These codes are
`binding` diagnostics and map to the usage exit category.

### RAXCLI2002

Declared validation failed: a value is outside `Minimum` or `Maximum`
(`out-of-range`, `below-minimum`, `above-maximum`), a path is invalid or does
not exist (`invalid-file-path`, `file-not-found` and their directory forms), or
an option's `Requires` or `ConflictsWith` rule is broken (`option-requires`,
`option-conflict`).

### RAXCLI2005

Conversion failed: a value is not a valid integer, number, GUID, Boolean or
choice (`invalid-integer`, `invalid-number`, `invalid-guid`, `invalid-boolean`,
`invalid-choice`), or a `[ConvertWith]` converter or `[ValidateWith]` validator
rejected it (`invalid-value`, `validation-failed`).

### RAXCLI2006

`environment-value-source`: an information diagnostic that accompanies
`RAXCLI2002` or `RAXCLI2005` when the rejected value came from an option's
environment variable, and names that variable.

## Execution

### RAXCLI4000

The command was cancelled, for example by Ctrl+C, before it completed. Ctrl+C,
Escape or the end of input while a `CommandPrompts` prompt waits also cancel the
command this way. The exit category is `Cancelled`, exit code 130.

### RAXCLI4001

A `CommandPrompts` prompt without a default needed an answer, but the command
could not ask for one. The diagnostic kind names the reason:
`prompt-json-output` (JSON output never prompts), `prompt-requires-terminal`
(standard input or standard error, where prompts are written, is not a
terminal; standard output may be redirected) or `prompt-disabled`
(`RAX_COMMANDLINE_NO_INPUT` is set, or the handler created the prompts with
`interactive: false`). Its argument is the prompt's question. Pass the value
another way, usually as an option, or give the prompt a default. The exit
category is `Usage`, exit code 2. The fault message is the diagnostic's
message, also when it is translated: override the `diagnostics.prompt-*` keys
to change it (since 0.14.0; before, a `faults.RAXCLI4001` message replaced the
English text).

### RAXCLI5000

The command failed unexpectedly: it threw an exception, or its fault had a code
that is not a valid identifier. The exception is not written to the output. Set
`RAX_COMMANDLINE_DEBUG=1` to write it to standard error, or log it with
`CommandApp.ExceptionObserver`. `DOTNET_ENVIRONMENT=Development` and an attached
debugger also write it to standard error. That text is stripped of control
characters other than line breaks and tabs, but not redacted: it can contain
paths and secrets, so keep both variables unset where standard error is
collected, such as in CI. The exit category is `HostFailure`, exit code 3.

## Processes

`ProcessRunner` in `RunicArtifex.CommandLine.Processes` returns these faults, also
available as `ProcessFaultCodes` constants. Policy messages and details are
normalized so that they do not leak the request's input.

### RAXCLI6001

The executable policy rejected the executable.

### RAXCLI6002

The executable policy rejected the working directory.

### RAXCLI6003

The executable policy returned an invalid decision.

### RAXCLI6004

The executable policy threw or could not evaluate the request safely.

### RAXCLI6005

The operating system could not start the process, for example because the
executable does not exist or is not executable.

### RAXCLI6006

The started process could not be observed safely to completion.

### RAXCLI6007

A Windows batch file (`.cmd` or `.bat`) was requested without opting in. A
command name such as `npm` can resolve to `npm.cmd`. Set
`allowWindowsBatchFiles: true` on `ProcessExecutionOptions` only for trusted
scripts.

### RAXCLI6008

A batch file path or argument contains a `cmd.exe` metacharacter
(`% ! ^ & | < > " ( )`) or a line break. These are rejected rather than
escaped. When arguments come from users, run the underlying executable instead,
for example `node` with the package's script path.

### RAXCLI6009

The output handler passed to `RunAsync` threw while the request was neither
cancelled nor timed out. The runner terminated the child and its descendants,
and the result is `ExecutionFailed`. The handler's exception is not part of the
result; log it in the handler.

### RAXCLI6010

`ProcessResult.EnsureCompleted` found a request whose timeout elapsed. The
runner already terminated the child and its descendants.

### RAXCLI6011

`ProcessResult.EnsureCompleted` found incomplete captured output. The fault's
`stream` detail is `standardOutput` or `standardError`, and its `reason` is
`truncated` when the child wrote more than the capture limit, or `drainTimedOut`
when a descendant held the pipe open after the child exited. Raise the limit,
or pass an output handler to process the output as it arrives.

## Build targets

`RunicArtifex.CommandLine` ships `buildTransitive/RunicArtifex.CommandLine.targets`, which every
project that references a Command Line package imports. Since 0.15 it
holds the old-name guards of the Runic Artifex rename (D079.11), `RAXCLI7001` to
`RAXCLI7003`: build errors for names that the rename replaced, each reported once
with the new name, through 1.0.x. Their list is
`RunicArtifex.CommandLine.RenamedNames.targets`, generated from
`eng/rename/old-names.json`. 0.15 listed no name; 0.16 lists the four package IDs
of Command Line 0.15 (`RAXCLI7001`); 0.17 also lists the three environment
variables that 0.16 renamed (`RAXCLI7003`). No build property or item was public.
Since 0.16 it also checks the compiler's version (`RAXCLI7004`).

### RAXCLI7001

A package whose ID was renamed is in the package graph: the project references
it by its former ID (`PackageReference`), or another package brings it in.
Packages of the old and the new IDs do not work together in one application;
the message names the new ID. Run `rax migrate` (`dnx RunicArtifex.Tool migrate`
without a tool manifest), or replace the old `PackageReference` by hand. A
package that another package brings in moves with that package: update it to a
release of the new names.

### RAXCLI7002

The project, one of its imports or the command line sets a build property or
item by a name that the rename replaced. The old name no longer applies; rename
it as the message says.

### RAXCLI7003

An environment variable of Command Line was renamed, and the old name is set
while the new one is not. The old name no longer applies; set the variable by
its new name and remove the old one from the environment. Since 0.17 the list
holds the three variables that 0.16 renamed: `RUNIC_COMMANDLINE_OUTPUT`, <!-- rax-rename: keep -->
`RUNIC_COMMANDLINE_NO_INPUT` and `RUNIC_COMMANDLINE_DEBUG` (now <!-- rax-rename: keep -->
`RAX_COMMANDLINE_OUTPUT`, `RAX_COMMANDLINE_NO_INPUT` and `RAX_COMMANDLINE_DEBUG`).
They are reported for one minor (D079.25).

The build reports it as an error. `CommandApp` reports it too, at run time: a
command fails with the fault `RAXCLI7003` and exit code 2 before its options are
bound, in human or JSON output; help, version and completion still work. The
message names the variables, never their values. A variable set beside its new
name is not reported, so a launcher that serves releases of both names can set
both.

### RAXCLI7004

The C# compiler is too old for the source generator. The generator embedded in
`RunicArtifex.CommandLine` is built against Roslyn 5.0, the compiler of the .NET SDK
10.0.1xx band, so every .NET 10 SDK loads it. An older compiler would skip it
with `CS9057`, and `RunicArtifex.CommandLine.Generated` (`GeneratedCommandCatalog`)
would be missing, so since 0.16 the build stops with this error instead. The
message names the compiler's version (`CompilerApiVersion`, for example
`roslyn4.14`). Only a C# project that receives the generator is checked: one
that references `RunicArtifex.CommandLine` directly, not only through another Runic Artifex
Command Line package.

**Fix:** build with the compiler of a .NET 10 SDK: `dotnet build`, or Visual
Studio, Rider or the C# Dev Kit with the SDK's compiler. A project without
`[Command]` methods, such as one with a
[hand-built catalog](../../../packages/dotnet/RunicArtifex.CommandLine/README.md#lower-level-registration),
does not need the generator and can set `RaxCommandLineSkipCompilerCheck` to
`true`.

## Source generator

The source generator embedded in `RunicArtifex.CommandLine` reports `RAXCLI9xxx`
compiler errors (and the `RAXCLI9039` and `RAXCLI9044` warnings) for `[Command]` methods it cannot
turn into catalog entries. The generator skips an invalid command, so fix every
error before relying on the generated catalog. Release tracking lives in
[`AnalyzerReleases.Shipped.md`](../../../packages/dotnet/RunicArtifex.CommandLine.Generators/AnalyzerReleases.Shipped.md).

### RAXCLI9001

Invalid generated command. A `[Command]` method must be an accessible
(`public` or `internal`), non-generic, ordinary `static` method whose containing
types are accessible and non-generic. Its name must be nonempty, and each
space-separated segment must start with a lowercase ASCII letter and contain
only lowercase letters, digits and hyphens; `help`, `version`, `output` and
`root` are reserved, as for [`RAXCLI0002`](#raxcli0002). Result types are checked separately (`RAXCLI9028`).

### RAXCLI9002

Invalid generated command parameter. Each parameter needs exactly one of
`[Argument]`, `[TrailingArguments]`, `[Option]` or `[FromServices]`, unless it is a context parameter
(`CancellationToken`, `CommandExecutionContext` or `ICommandConsole`). Remove the
extra attribute or add the missing one.

### RAXCLI9003

Unsupported generated command type. The message names the parameter, its
type and the reason it cannot be bound:

- An argument or option binds `string`, `int`, `long`, `double`, `decimal`,
  `bool`, `Guid`, `FileInfo`, `DirectoryInfo`, an enum, a nullable of these, or
  an array or `IReadOnlyList<T>` of them. Add `[ConvertWith]` for another type,
  or use `[FromServices]` to inject it.
- Positional arguments cannot be Boolean; use an option flag.
- `[TrailingArguments]` binds an array or `IReadOnlyList<T>` of those types.
- A `[FromServices]` type and the types that contain it must be `public` or
  `internal`, and containing types must not be generic or file-local.
- The generator cannot resolve the type. Source generators all run against the
  code you wrote and do not see each other's output, so a type that another
  generator emits is unknown to the command generator even though the rest of
  the build compiles against it. A Translations text class such as
  `HelloText` is such a type. Inject a type declared in source or a referenced
  assembly instead; for Translations, inject `ITranslationManager` and
  create the text class in the command:

  ```csharp
  [Command("hello")]
  internal static string Hello([FromServices] ITranslationManager translations) =>
      new HelloText(translations).Messages.greeting;
  ```

  The same message appears, next to `CS0246`, when the type is not declared at
  all.

### RAXCLI9004

Duplicate generated command name. Two `[Command]` methods declare the same
command path. Rename one of them.

### RAXCLI9005

Invalid generated command metadata. The message names the invalid item: a
parameter ID, option spelling or alias (including the reserved `--help`, `-h`
and `--version`), duplicate IDs or spellings within a command, a numeric range
or a default outside it, a result payload type, a second `[TrailingArguments]`
parameter of the same command, a command display spelling (`Spelling`) that
`CommandBuilder.Spelling` would reject, or a description key or long
description key (`DescriptionKey`, `LongDescriptionKey`) that is empty, longer
than 128 characters or contains control characters.

### RAXCLI9020

Multi-value argument is not last. Only the final positional argument may set
`AllowMultipleValues`; move it to the end or make it an option.

### RAXCLI9021

By-reference command parameter. `ref`, `in`, `out` and `ref readonly`
parameters cannot be bound. Pass the value by value.

### RAXCLI9022

Default value on an unbound command parameter. A C# default only applies to an
`[Argument]` or `[Option]`. Remove the default or bind the parameter. An injected
`CancellationToken` may declare `= default`, so it can stay last after defaulted
options as CA1068 recommends.

### RAXCLI9023

Required parameter with a default value. `Required = true` on an `[Option]` or
an `[Argument]` and a C# default contradict each other. Remove one of them.

### RAXCLI9024

Flag defaults to true. A Boolean option is a presence flag, so a `true` default
could never be turned off. Default to `false` and invert the name (for example
`--no-cache`), or use `bool?` to accept an explicit value. `= false` is optional,
and help shows no default for a flag either way.

### RAXCLI9025

List option with a default value. Array and list options default to empty.
Remove the C# default and apply a fallback in the command body.

### RAXCLI9026

`AllowMultipleValues` does not match the parameter type. Set it exactly when the
parameter is an array or `IReadOnlyList<T>`.

### RAXCLI9027

Occurrence policy on a scalar option. `AllowMultipleOccurrences` applies only to
list options; remove it from a scalar option.

### RAXCLI9028

Missing command result metadata. A command that returns a type other than
`string`, `void`, `Task`, `ValueTask` or `CommandUnit` must declare
`[CommandResult("<name>/<major>", typeof(MyJsonContext))]` so its JSON payload
has an identity and source-generated metadata. The same holds when the result
is wrapped in `Task<T>`, `ValueTask<T>` or `CommandOutcome<T>`: a
`CommandOutcome<CommandUnit>` command needs no metadata and behaves like a
`void` command, with the payload type `rax.unit/1`. An `int` or `long` result is
payload data, not the process exit code: to choose the exit code, return
`CommandOutcome<T>` with a `CommandExitCategory`, or configure an
`IExitCodePolicy`. An empty payload type is reported as `RAXCLI9005`, an
unusable context as `RAXCLI9041` and a context without the result type as
`RAXCLI9042`.

### RAXCLI9029

Multiple default commands. At most one command may be marked
`[DefaultCommand]` or `[RootCommand]`; every marked command is reported and none
becomes the default.

### RAXCLI9030

Invalid command converter. The `[ConvertWith]` type must be an accessible,
closed, non-abstract class or struct implementing
`ICommandValueConverter<T>` for the parameter type, with a concrete static
implementation.

### RAXCLI9031

Invalid command validator. The `[ValidateWith]` type must be an accessible,
closed, non-abstract class or struct implementing `ICommandValueValidator<T>`
for the parameter type, with a concrete static implementation.

### RAXCLI9032

Converter on a Boolean flag. A Boolean option is a presence flag and takes no
text to convert. Use a value-taking parameter type for text conversion.

### RAXCLI9033

Conversion metadata on an unbound parameter. `[ConvertWith]` and
`[ValidateWith]` apply only to `[Argument]` and `[Option]` parameters.

### RAXCLI9034

Converter on a list parameter. List binding converts each element with the
built-in scalar conversions, so `[ConvertWith]` cannot be applied to an array or
list parameter.

### RAXCLI9035

Required argument after an optional argument. Positional arguments bind in
order, so a required argument cannot follow one that is nullable, has a C#
default or accepts multiple values. Make the later argument optional too, or
move the required argument first. Without this check the catalog would fail
at startup with `RAXCLI0015`.

### RAXCLI9036

Numeric bounds on a non-numeric parameter. `Minimum` and `Maximum` apply only
to `int`, `long`, `double` and `decimal` parameters (or arrays, lists and
nullables of them). Remove the bounds, change the parameter type, or validate
the value with `[ValidateWith]`. A parameter with `[ConvertWith]` may keep
bounds; they then check the raw text as a number.

### RAXCLI9037

Invalid path metadata. `MustExist = true` needs a path kind: use a `FileInfo`
or `DirectoryInfo` parameter, or set `PathKind = CommandPathKind.File` or
`CommandPathKind.Directory` on a string. `PathKind` must be a defined
`CommandPathKind` value. Without this check the catalog would fail at startup
with `RAXCLI0021`.

### RAXCLI9038

Invalid option relationship. `Requires` and `ConflictsWith` name other options
by stable ID, not spelling: parameter `dryRun` has ID `dry-run`, not
`--dry-run`. An option cannot name itself or a positional argument. Without
this check the catalog would fail at startup with `RAXCLI0022`.

### RAXCLI9039

Option relationship names an unknown option. The ID in `Requires` or
`ConflictsWith` is not an option of the same command method. This is a
warning because a global option added with
`GeneratedCommandCatalog.Create(builder => builder.GlobalOption(...))` is
invisible to the generator; if the ID names such an option, suppress the
warning. Otherwise the catalog fails at startup with `RAXCLI0022`.

### RAXCLI9040

Default command is not a root command. `[DefaultCommand]` and `[RootCommand]` apply only to a
single-segment command such as `[Command("list")]`, not to
`[Command("config show")]`. Without this check the catalog would fail at
startup with `RAXCLI0018`.

### RAXCLI9041

Invalid command result JSON context. The type in
`[CommandResult(payloadType, typeof(MyJsonContext))]` must be an accessible
(`public` or `internal`) class deriving from `JsonSerializerContext`, with
accessible containing types.

### RAXCLI9042

JSON context lacks the command result type. Add
`[JsonSerializable(typeof(MyResult))]` for the command's exact result type to
the context named in `[CommandResult]`.

### RAXCLI9043

Invalid command group description. The path in `[CommandGroup("config")]`
must be a leading part of at least one generated command name, such as
`config` for `[Command("config show")]`; it must not name a command itself, and
each group is described once. A misspelled path would otherwise add an empty
group to help.

### RAXCLI9044

Command result JSON context does not use camelCase. The context named in
`[CommandResult(payloadType, typeof(MyJsonContext))]` keeps the C# property
names, so the payload is written as `{"Output":…}`. The `rax.commandline/1`
envelope and Runic Artifex payloads use camelCase names, which a JSON consumer expects
throughout one response. Declare the policy on the context:

```csharp
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MyResult))]
internal sealed partial class MyJsonContext : JsonSerializerContext;
```

`[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]` also selects
camelCase. A context without `[JsonSourceGenerationOptions]` counts as not
camelCase. Results without property names, such as numbers, strings, enums or
lists of them, are not reported. Changing the policy renames the payload
properties, which breaks consumers of an existing payload type: keep the names
of a published payload with `#pragma warning disable RAXCLI9044` or `<NoWarn>`,
and switch to camelCase with the next major of that payload type.

### RAXCLI9045

Option spelled like the output selector. An `[Option]` of a generated command
is named like the catalog's output selector or one of its hidden aliases, or has
such an alias: `--format` when the assembly declares no other selector, or the
spellings of its `[assembly: OutputSelector(...)]`. Catalog validation would
report [`RAXCLI0026`](#raxcli0026) when the catalog is built at run time. Rename the
option, or let the command keep it and give the selector another spelling:

```csharp
[assembly: OutputSelector("--output-format")]
```

The generated catalog then declares that selector, so `--format` belongs to the
command, and the generator checks options against `--output-format` instead.
A selector declared only at run time, with `CommandCatalogBuilder.OutputSelector(...)`
in `GeneratedCommandCatalog.Create(configure)`, is not visible to the generator,
so this is a warning; prefer the attribute, or suppress the warning where
`configure` declares another selector. Other spellings, including `--output`,
are not reported unless the assembly declares them.

### RAXCLI9046

Invalid output selector. The spellings of `[assembly: OutputSelector(name,
hiddenAliases)]` must be long option spellings (`--`, a lowercase letter, then
lowercase letters, digits or hyphens) other than `--help` and `--version`, each
given once, as `CommandCatalogBuilder.OutputSelector` requires. The generated
catalog does not declare an invalid selector.

### RAXCLI9047

Choices on a flag. A Boolean option is a presence flag that binds no value, so
`Choices` in its `[Option]` could never apply, and catalog validation would
report `RAXCLI0029` at run time. Remove `Choices`, or use a string or enum
option.
