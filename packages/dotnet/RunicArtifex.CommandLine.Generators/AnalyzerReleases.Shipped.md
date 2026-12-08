; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

; Release headers must be System.Version values. From 0.8.0 a release has a plain version, which is its own
; header: ## Release 0.8.0. The earlier preview releases map X.Y.Z-preview.N to the fourth component X.Y.Z.N:
; Release 0.6.0.1 is 0.6.0-preview.1 and 0.7.0.2 is 0.7.0-preview.2. Headers sort in release order, since
; 0.8.0 sorts after every 0.7.0.N.
; Releases up to 0.6.0-preview.1 were built in the rax-sdk repository; each rule is listed under the
; first published RunicArtifex.CommandLine package whose generator contained it.

## Release 0.2.0.1

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9001 | RunicArtifex.CommandLine | Error | Invalid generated command
RAXCLI9002 | RunicArtifex.CommandLine | Error | Invalid generated command parameter
RAXCLI9003 | RunicArtifex.CommandLine | Error | Unsupported generated command type
RAXCLI9004 | RunicArtifex.CommandLine | Error | Duplicate generated command name
RAXCLI9005 | RunicArtifex.CommandLine | Error | Invalid generated command metadata

## Release 0.6.0.1

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9020 | RunicArtifex.CommandLine | Error | Multi-value argument is not last
RAXCLI9021 | RunicArtifex.CommandLine | Error | By-reference command parameter
RAXCLI9022 | RunicArtifex.CommandLine | Error | Default value on an unbound command parameter
RAXCLI9023 | RunicArtifex.CommandLine | Error | Required option with a default value
RAXCLI9024 | RunicArtifex.CommandLine | Error | Flag defaults to true
RAXCLI9025 | RunicArtifex.CommandLine | Error | List option with a default value
RAXCLI9026 | RunicArtifex.CommandLine | Error | AllowMultipleValues does not match the parameter type
RAXCLI9027 | RunicArtifex.CommandLine | Error | Occurrence policy on a scalar option
RAXCLI9028 | RunicArtifex.CommandLine | Error | Invalid generated command result metadata
RAXCLI9029 | RunicArtifex.CommandLine | Error | Multiple default commands

## Release 0.6.0.2

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9030 | RunicArtifex.CommandLine | Error | Invalid command converter
RAXCLI9031 | RunicArtifex.CommandLine | Error | Invalid command validator
RAXCLI9032 | RunicArtifex.CommandLine | Error | Converter on a Boolean flag
RAXCLI9033 | RunicArtifex.CommandLine | Error | Conversion metadata on an unbound parameter
RAXCLI9034 | RunicArtifex.CommandLine | Error | Converter on a list parameter

## Release 0.6.0.4

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9035 | RunicArtifex.CommandLine | Error | Required argument after an optional argument
RAXCLI9036 | RunicArtifex.CommandLine | Error | Numeric bounds on a non-numeric parameter
RAXCLI9037 | RunicArtifex.CommandLine | Error | Invalid path metadata
RAXCLI9038 | RunicArtifex.CommandLine | Error | Invalid option relationship
RAXCLI9039 | RunicArtifex.CommandLine | Warning | Option relationship names an unknown option
RAXCLI9040 | RunicArtifex.CommandLine | Error | Default command is not a root command
RAXCLI9041 | RunicArtifex.CommandLine | Error | Invalid command result JSON context
RAXCLI9042 | RunicArtifex.CommandLine | Error | JSON context lacks the command result type
RAXCLI9043 | RunicArtifex.CommandLine | Error | Invalid command group description

## Release 0.8.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9044 | RunicArtifex.CommandLine | Warning | Command result JSON context does not use camelCase
RAXCLI9045 | RunicArtifex.CommandLine | Warning | Option spelled like the default output selector

## Release 0.11.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9046 | RunicArtifex.CommandLine | Error | Invalid output selector

## Release 0.15.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RAXCLI9047 | RunicArtifex.CommandLine | Error | Choices on a flag
