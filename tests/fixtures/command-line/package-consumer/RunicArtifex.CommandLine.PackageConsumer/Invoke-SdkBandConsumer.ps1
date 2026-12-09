# Builds and runs the package consumer (Consumer.csproj.in, Program.cs.in) of the candidate packages on one .NET SDK,
# by default 10.0.115: the 10.0.1xx band, whose compiler is Roslyn 5.0, the oldest Runic Artifex supports (D088.6). The
# generator in RunicArtifex.CommandLine must load there (no CS8032 or CS9057) and produce the catalog the consumer runs, and a
# compiler older than the generator's Roslyn must stop the build with RAXCLI7004 instead of skipping the generator.
#
#   pwsh -NoProfile -File Invoke-SdkBandConsumer.ps1 -PackageVersion <version> -PackageDirectory <candidate feed>
#       [-Sdk 10.0.115] [-DotNet <dotnet executable>]
#
# Pack first (eng/pack.sh). The SDK must be installed beside the given dotnet: CI adds it with actions/setup-dotnet
# beside the repository's own; locally, dotnet-install.sh --version 10.0.115 --install-dir <temporary directory>, or
# the 10.0.1xx SDK of the development shell's nixpkgs (CONTRIBUTING.md). The consumer's global.json selects exactly
# that SDK, without roll-forward. Managed only: Invoke-PackageConsumer.ps1 covers NativeAOT and the tutorials on the
# repository's SDK.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?(\+[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$')]
    [string] $PackageVersion,

    [Parameter(Mandatory)]
    [string] $PackageDirectory,

    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')]
    [string] $Sdk = '10.0.115',

    [string] $DotNet = 'dotnet',

    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# The compiler of each band this check knows; another SDK is built and run without this assertion.
$expectedCompiler = @{ '10.0.1' = 'roslyn5.0' }
# A compiler older than the generator's Roslyn 5.0. No .NET 10 SDK has one, so the build reports Visual Studio 17.14's:
# the check reads CompilerApiVersion, the property NuGet also selects analyzer folders by.
$olderCompiler = 'roslyn4.14'

# NuGet ignores build metadata when identifying packages and naming archives.
$PackageVersion = $PackageVersion.Split('+')[0]
$feed = (Resolve-Path -LiteralPath $PackageDirectory).Path
foreach ($package in @('RunicArtifex.CommandLine', 'RunicArtifex.CommandLine.Processes', 'RunicArtifex.CommandLine.Spectre')) {
    $candidate = Join-Path $feed "$package.$PackageVersion.nupkg"
    if (-not (Test-Path -LiteralPath $candidate -PathType Leaf)) {
        throw "Candidate package is missing: $candidate. Pack first (eng/pack.sh); this check never packs or substitutes a published Runic Artifex package."
    }
}

$runRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('rax-cli-sdk-band-' + [Guid]::NewGuid().ToString('N'))
$consumerDirectory = Join-Path $runRoot 'consumer'
$consumerProject = Join-Path $consumerDirectory 'Consumer.csproj'

# Runs dotnet in the consumer directory, where global.json selects the SDK, and returns its exit code and output.
function Invoke-Consumer {
    param([Parameter(Mandatory, Position = 0)][string[]] $Arguments)

    Write-Host "`n> dotnet $($Arguments -join ' ')"
    Push-Location -LiteralPath $consumerDirectory
    try {
        $output = (& $DotNet @Arguments 2>&1 | ForEach-Object { "$_" }) -join "`n"
        $exitCode = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }
    Write-Host $output
    return [pscustomobject]@{ ExitCode = $exitCode; Output = $output }
}

$previousEnvironment = @{}
foreach ($name in @('NUGET_PACKAGES', 'DOTNET_CLI_TELEMETRY_OPTOUT', 'DOTNET_NOLOGO', 'DOTNET_SKIP_FIRST_TIME_EXPERIENCE')) {
    $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name)
}
try {
    New-Item -ItemType Directory -Path $consumerDirectory | Out-Null
    [ordered]@{ sdk = [ordered]@{ version = $Sdk; rollForward = 'disable' } } | ConvertTo-Json |
        Set-Content -LiteralPath (Join-Path $runRoot 'global.json') -Encoding utf8NoBOM
    (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Consumer.csproj.in') -Raw).Replace('@PACKAGE_VERSION@', $PackageVersion) |
        Set-Content -LiteralPath $consumerProject -Encoding utf8NoBOM
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Program.cs.in') -Destination (Join-Path $consumerDirectory 'Program.cs')
    $escapedFeed = [System.Security.SecurityElement]::Escape($feed)
    @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="owned-command-line-feed" value="$escapedFeed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="owned-command-line-feed">
      <package pattern="RunicArtifex.CommandLine" />
      <package pattern="RunicArtifex.CommandLine.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="Microsoft.*" />
      <package pattern="runtime.*" />
      <package pattern="System.*" />
      <package pattern="Spectre.*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -LiteralPath (Join-Path $consumerDirectory 'NuGet.Config') -Encoding utf8NoBOM

    # A fresh package cache, so the consumer resolves only the candidates and their declared dependencies.
    $env:NUGET_PACKAGES = Join-Path $runRoot 'packages'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'

    $selected = Invoke-Consumer @('--version')
    if ($selected.ExitCode -ne 0) { throw "SDK $Sdk is not installed beside $DotNet." }
    if ($selected.Output.Trim() -ne $Sdk) { throw "global.json selected SDK $($selected.Output.Trim()), not $Sdk." }
    $compiler = Invoke-Consumer @('msbuild', $consumerProject, '-nologo', '-getProperty:CompilerApiVersion')
    if ($compiler.ExitCode -ne 0) { throw 'Could not read CompilerApiVersion.' }
    $compilerVersion = $compiler.Output.Trim()
    foreach ($band in $expectedCompiler.Keys) {
        if ($Sdk.StartsWith($band, [StringComparison]::Ordinal) -and $compilerVersion -ne $expectedCompiler[$band]) {
            throw "SDK $Sdk's compiler is $compilerVersion, not $($expectedCompiler[$band])."
        }
    }

    # Consumer.csproj.in treats warnings as errors, which already makes CS8032 (the generator cannot load) and CS9057
    # (built against a newer Roslyn) fatal; check them by name too, so the failure says what happened. Build servers
    # are off so that no compiler server of this SDK outlives the run.
    $build = Invoke-Consumer @('build', $consumerProject, '--configuration', $Configuration, '--disable-build-servers')
    foreach ($code in @('CS8032', 'CS9057')) {
        if ($build.Output.Contains($code)) { throw "SDK $Sdk reported $code`: the Runic Artifex Command Line generator did not load." }
    }
    if ($build.ExitCode -ne 0) { throw "The consumer did not build on SDK $Sdk (exit code $($build.ExitCode))." }
    $run = Invoke-Consumer @('run', '--project', $consumerProject, '--configuration', $Configuration, '--no-build')
    if ($run.ExitCode -ne 0) { throw "The consumer failed on SDK $Sdk with exit code $($run.ExitCode)." }

    # A compiler older than the generator's Roslyn must fail with RAXCLI7004, not skip the generator (CS9057) and leave
    # RunicArtifex.CommandLine.Generated missing; the documented opt-out builds.
    $rejected = Invoke-Consumer @('build', $consumerProject, '--configuration', $Configuration, '--no-restore', '--disable-build-servers', "-p:CompilerApiVersion=$olderCompiler")
    if ($rejected.ExitCode -eq 0) { throw "A $olderCompiler compiler built without RAXCLI7004." }
    if (-not ($rejected.Output.Contains('error RAXCLI7004') -and $rejected.Output.Contains("this build's compiler is $olderCompiler"))) {
        throw "A $olderCompiler compiler did not fail with RAXCLI7004."
    }
    $optedOut = Invoke-Consumer @('build', $consumerProject, '--configuration', $Configuration, '--no-restore', '--disable-build-servers', "-p:CompilerApiVersion=$olderCompiler", '-p:RaxCommandLineSkipCompilerCheck=true')
    if ($optedOut.ExitCode -ne 0 -or $optedOut.Output.Contains('RAXCLI7004')) {
        throw 'RaxCommandLineSkipCompilerCheck=true did not skip RAXCLI7004.'
    }

    Write-Host "`nSDK $Sdk ($compilerVersion): the package consumer built and ran from $feed; $olderCompiler failed with RAXCLI7004."
}
finally {
    foreach ($name in $previousEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name])
    }
    if (Test-Path -LiteralPath $runRoot) {
        Remove-Item -LiteralPath $runRoot -Recurse -Force
    }
}
