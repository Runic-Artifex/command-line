using System.Diagnostics;
using System.Reflection;
using System.Text;
using RunicArtifex.CommandLine.Generators;

namespace RunicArtifex.CommandLine.Tests;

// RAXCLI7004 (D088.6): buildTransitive/RunicArtifex.CommandLine.targets fails the build when the compiler is older than the Roslyn
// the generator builds against, instead of letting the compiler skip the generator with CS9057. These cases build a
// project that imports the shipped targets and stands in for the SDK's CoreCompile; CompilerApiVersion is what the SDK
// sets from its compiler. eng/ci builds and runs a real consumer of the packed packages on SDK 10.0.115 (Roslyn 5.0),
// and makes it fail with RAXCLI7004 there (Invoke-SdkBandConsumer.ps1).
internal sealed class CompilerCheckTests
{
    private const string GeneratorPath = "packages/runicartifex.commandline/0.0.0/analyzers/dotnet/cs/RunicArtifex.CommandLine.Generators.dll";

    // The Roslyn the generator references, such as 5.0 (GeneratorTests.ReferencesLowestSupportedCompiler pins it).
    private static Version GeneratorRoslyn()
    {
        AssemblyName reference = typeof(CommandLineGenerator).Assembly.GetReferencedAssemblies()
            .Single(static reference => reference.Name == "Microsoft.CodeAnalysis");
        return new Version(reference.Version!.Major, reference.Version.Minor);
    }

    // The compiler API version just below a Roslyn version: 4.99 below 5.0, 5.2 below 5.3.
    private static string Below(Version version) => version.Minor > 0
        ? $"roslyn{version.Major}.{version.Minor - 1}"
        : $"roslyn{version.Major - 1}.99";

    [Test, DisplayName("compiler-check/older-compiler-fails-with-raxcli7004")]
    public ValueTask OlderCompilerFails()
    {
        Version floor = GeneratorRoslyn();
        using var directory = new FixtureDirectory();
        string project = directory.Project();
        // Visual Studio 17.14's compiler, and the version just below the generator's Roslyn.
        foreach (string compiler in new[] { "roslyn4.14", Below(floor) }.Distinct())
        {
            (int exitCode, string output) = Build(project, $"-p:CompilerApiVersion={compiler}");
            AssertEx.True(exitCode != 0, compiler + "\n" + output);
            string[] errors = Errors(output);
            AssertEx.Equal(1, errors.Length, compiler + "\n" + output);
            AssertEx.True(errors[0].Contains(
                $"error RAXCLI7004: RunicArtifex.CommandLine needs a C# compiler with Roslyn {floor.Major}.{floor.Minor} or later (.NET SDK 10.0.100 or later), but this build's compiler is {compiler}. Its source generator would not load (CS9057)",
                StringComparison.Ordinal), compiler + "\n" + output);
            AssertEx.True(errors[0].Contains("set RaxCommandLineSkipCompilerCheck to true", StringComparison.Ordinal), output);
        }

        return ValueTask.CompletedTask;
    }

    [Test, DisplayName("compiler-check/generator-roslyn-and-newer-compilers-pass")]
    public ValueTask SupportedCompilersPass()
    {
        Version floor = GeneratorRoslyn();
        using var directory = new FixtureDirectory();
        string project = directory.Project();
        // The floor is the generator's own Roslyn; 10.0 compares as a version, not as text.
        foreach (string compiler in new[] { $"roslyn{floor.Major}.{floor.Minor}", "roslyn5.0", "roslyn5.9", "roslyn10.0" }.Distinct())
        {
            (int exitCode, string output) = Build(project, $"-p:CompilerApiVersion={compiler}");
            AssertEx.Equal(0, exitCode, compiler + "\n" + output);
            AssertEx.True(!output.Contains("RAXCLI7004", StringComparison.Ordinal), compiler + "\n" + output);
        }

        return ValueTask.CompletedTask;
    }

    [Test, DisplayName("compiler-check/opt-out-other-languages-and-builds-without-the-generator-pass")]
    public ValueTask UncheckedBuildsPass()
    {
        using var directory = new FixtureDirectory();
        string project = directory.Project();
        foreach (string[] arguments in new[]
        {
            // The documented opt-out.
            new[] { "-p:CompilerApiVersion=roslyn4.14", "-p:RaxCommandLineSkipCompilerCheck=true" },
            // A project that gets the targets through another RunicArtifex.CommandLine package, without the analyzers.
            new[] { "-p:CompilerApiVersion=roslyn4.14", "-p:WithGenerator=false" },
            // The generator is C# only.
            new[] { "-p:CompilerApiVersion=roslyn4.14", "-p:Language=VB" },
            // A compiler whose API version is unknown is not judged.
            new[] { "-p:CompilerApiVersion=" },
            new[] { "-p:CompilerApiVersion=custom" },
        })
        {
            (int exitCode, string output) = Build(project, arguments);
            string context = string.Join(' ', arguments) + "\n" + output;
            AssertEx.Equal(0, exitCode, context);
            AssertEx.True(!output.Contains("RAXCLI7004", StringComparison.Ordinal), context);
        }

        return ValueTask.CompletedTask;
    }

    private static string[] Errors(string output) => output.Split('\n')
        .Select(static line => line.Trim())
        .Where(static line => line.Contains(": error ", StringComparison.Ordinal))
        .ToArray();

    private static string RepositoryRoot()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "RunicArtifex.CommandLine.slnx"))) root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("Repository root not found.");
        return root;
    }

    private static (int ExitCode, string Output) Build(string project, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(project)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string argument in new[] { "msbuild", project, "-t:CoreCompile", "-nologo", "-noAutoResponse", "-nodeReuse:false", "-v:m", "-clp:NoSummary" }.Concat(arguments))
            start.ArgumentList.Add(argument);
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        using Process process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(120_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("dotnet msbuild did not finish.");
        }

        Task.WaitAll(output, error);
        return (process.ExitCode, output.Result + error.Result);
    }

    private sealed class FixtureDirectory : IDisposable
    {
        private readonly string _path = Path.Combine(Path.GetTempPath(), "rax-compiler-check-" + Guid.NewGuid().ToString("N"));

        public FixtureDirectory() => Directory.CreateDirectory(_path);

        // A C# project that receives the generator from the package (and an unrelated analyzer), imports the shipped
        // targets, and stands in for the SDK's CoreCompile, which the check runs before.
        public string Project()
        {
            string targets = Path.Combine(RepositoryRoot(), "packages", "dotnet", "RunicArtifex.CommandLine", "buildTransitive", "RunicArtifex.CommandLine.targets");
            string project = Path.Combine(_path, "App.proj");
            File.WriteAllText(project, $"""
                <Project>
                  <PropertyGroup>
                    <Language Condition="'$(Language)' == ''">C#</Language>
                  </PropertyGroup>
                  <ItemGroup>
                    <Analyzer Include="packages/other/1.0.0/analyzers/dotnet/cs/Other.Generators.dll" />
                    <Analyzer Include="{GeneratorPath}" Condition="'$(WithGenerator)' != 'false'" />
                  </ItemGroup>
                  <Import Project="{targets}" />
                  <Target Name="CoreCompile" />
                </Project>
                """, new UTF8Encoding(false));
            return project;
        }

        public void Dispose()
        {
            try { Directory.Delete(_path, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
