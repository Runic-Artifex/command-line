#!/usr/bin/env bash
# Builds the solution and runs the managed suites, then the examples.
# --managed-only stops after the managed suites; CI runs them that way on Windows and macOS.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
managed_only=false
case "${1-}" in
  "") ;;
  --managed-only) managed_only=true ;;
  *) echo "Usage: eng/test.sh [--managed-only]" >&2; exit 64 ;;
esac
solution=RunicArtifex.CommandLine.slnx
dotnet restore "$solution"
dotnet build "$solution" -c Release --no-restore -p:RaxCommandLineBuildMode=Verification
# TUnit test applications on Microsoft.Testing.Platform. Each writes a TRX report and Cobertura coverage to
# artifacts/test-results/<suite>, which CI uploads; see CONTRIBUTING.md. A failing suite does not stop the
# others, so one run reports every failure.
# The TextCatalog suite is out of the solution and this list until it moves to Translations 0.17 (rename plan §6.4,
# step C2): it compiles the framework-text catalog, which 0.16 ships in the renamed format, with the released
# Runic.Translations.Build, which compiles a project's own catalog only in the former one.
failed_suites=""
for project in \
  tests/dotnet/RunicArtifex.CommandLine.Contracts.Tests/RunicArtifex.CommandLine.Contracts.Tests.csproj \
  tests/dotnet/RunicArtifex.CommandLine.Hosting.Tests/RunicArtifex.CommandLine.Hosting.Tests.csproj \
  tests/dotnet/RunicArtifex.CommandLine.Processes.Tests/RunicArtifex.CommandLine.Processes.Tests.csproj \
  tests/dotnet/RunicArtifex.CommandLine.Tests/RunicArtifex.CommandLine.Tests.csproj; do
  suite="$(basename "$project" .csproj)"
  results="$root/artifacts/test-results/$suite"
  rm -rf "$results"
  dotnet run --project "$project" -c Release --no-build -- \
    --results-directory "$results" --report-trx --report-trx-filename "$suite.trx" \
    --coverage --coverage-output-format cobertura --coverage-output "$suite.cobertura.xml" || failed_suites+=" $suite"
done
if [[ -n "$failed_suites" ]]; then echo "Failed suites:$failed_suites" >&2; exit 1; fi
if [[ "$managed_only" == true ]]; then exit 0; fi
# The example suites show RunicArtifex.CommandLine.Testing without a test framework.
for project in \
  examples/command-line/Tests/HelloCli.ExampleTests.csproj \
  examples/command-line/wpf/Tests/ReportApp.Tests.csproj; do
  dotnet run --project "$project" -c Release --no-build
done
dotnet run --project examples/command-line/ProcessInput/ProcessInput.csproj -c Release --no-build -- stone and gold
python3 examples/command-line/localized/verify.py --configuration Release
