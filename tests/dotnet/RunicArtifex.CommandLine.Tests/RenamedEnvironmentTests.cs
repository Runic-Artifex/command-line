using System.Globalization;
using System.Text.Json;
using RunicArtifex.CommandLine.Testing;

namespace RunicArtifex.CommandLine.Tests;

// The old-name guard at run time (D079.25, D099.4): for one minor, CommandApp fails an invocation while a variable of a
// former name is set and its new name is not (RAXCLI7003, exit code 2), as the build does (OldNameGuardsTests).
internal sealed class RenamedEnvironmentTests
{
    private const string FormerOutput = "RUNIC_COMMANDLINE_OUTPUT"; // rax-rename: keep
    private const string FormerNoInput = "RUNIC_COMMANDLINE_NO_INPUT"; // rax-rename: keep
    private const string FormerDebug = "RUNIC_COMMANDLINE_DEBUG"; // rax-rename: keep
    private const string Value = "former-value";

    private sealed class Run
    {
        internal bool HandlerRan;
    }

    private static void Contains(string expected, string actual) =>
        AssertEx.True(actual.Contains(expected, StringComparison.Ordinal), $"Expected to find:\n{expected}\nin:\n{actual}");

    private static CommandApp App(ICommandConsole console, Run run, IReadOnlyDictionary<string, string?> variables)
    {
        var handler = new TestHandler((_, _, _) =>
        {
            run.HandlerRan = true;
            return ValueTask.FromResult(CommandOutcome.Success(new TestResult(1, "ran")));
        });
        CommandCatalog catalog = new CommandCatalogBuilder().Command<TestOptions, TestHandler, TestResult>("run", command => command
            .BindWith(new TestBinder()).CreateHandlerWith(new TestHandlerFactory(_ => handler)).Produces(new TestCodec())).Build();
        return new CommandApp(catalog)
        {
            Name = "renamed", Version = "1.2.3", Console = console, ParseSettings = CommandTestEnvironment.Capture(variables),
            HandleTerminationSignals = false, Culture = CultureInfo.InvariantCulture,
        };
    }

    [Test, DisplayName("renamed-environment/a-former-name-fails-the-invocation")]
    public async ValueTask FormerNameFailsTheInvocation()
    {
        var console = new TestCommandConsole();
        var run = new Run();
        int exitCode = await App(console, run, new Dictionary<string, string?> { [FormerNoInput] = Value }).RunAsync(["run"]);

        AssertEx.Equal(CommandExitCodes.Validation, exitCode);
        AssertEx.True(!run.HandlerRan, "The handler ran although a former variable is set.");
        AssertEx.Equal("", console.StandardOutput);
        // A validation failure: the message alone, without the usage line a parse error adds.
        AssertEx.Equal(
            "The environment variable " + FormerNoInput + " is set, but it was renamed to RAX_COMMANDLINE_NO_INPUT, and the former " +
            "name no longer applies. Set RAX_COMMANDLINE_NO_INPUT instead and remove " + FormerNoInput + " from the environment.\n",
            console.StandardError);
        // It names variables, never their values.
        AssertEx.True(!console.StandardError.Contains(Value, StringComparison.Ordinal), console.StandardError);
    }

    [Test, DisplayName("renamed-environment/every-former-name-is-named")]
    public async ValueTask EveryFormerNameIsNamed()
    {
        var console = new TestCommandConsole();
        var run = new Run();
        var variables = new Dictionary<string, string?> { [FormerOutput] = "human", [FormerNoInput] = "1", [FormerDebug] = "1" };
        AssertEx.Equal(CommandExitCodes.Validation, await App(console, run, variables).RunAsync(["run"]));
        AssertEx.True(!run.HandlerRan, "The handler ran although former variables are set.");
        Contains(
            "Environment variables of former names are set, which were renamed and no longer apply: " +
            FormerOutput + " (now RAX_COMMANDLINE_OUTPUT), " + FormerNoInput + " (now RAX_COMMANDLINE_NO_INPUT), " +
            FormerDebug + " (now RAX_COMMANDLINE_DEBUG). Set the new names instead and remove the former ones from the environment.",
            console.StandardError);
    }

    [Test, DisplayName("renamed-environment/quiet-beside-the-new-name")]
    public async ValueTask QuietBesideTheNewName()
    {
        // A launcher that serves releases of both names sets both; the new one applies. An empty value counts as unset.
        var console = new TestCommandConsole();
        var run = new Run();
        var variables = new Dictionary<string, string?>
        {
            [FormerOutput] = "json", [CommandOutputClassifier.EnvironmentVariableName] = "human",
            [FormerNoInput] = "",
        };
        AssertEx.Equal(0, await App(console, run, variables).RunAsync(["run"]));
        AssertEx.True(run.HandlerRan, "The handler did not run.");
        AssertEx.Equal("1:ran\n", console.StandardOutput);
        AssertEx.Equal("", console.StandardError);
    }

    [Test, DisplayName("renamed-environment/help-and-version-are-not-checked")]
    public async ValueTask HelpAndVersionAreNotChecked()
    {
        var variables = new Dictionary<string, string?> { [FormerDebug] = "1" };
        foreach (string[] args in new[] { new[] { "--help" }, ["--version"], ["run", "--help"] })
        {
            var console = new TestCommandConsole();
            AssertEx.Equal(0, await App(console, new Run(), variables).RunAsync(args), string.Join(" ", args));
            AssertEx.True(!console.StandardError.Contains("RAXCLI7003", StringComparison.Ordinal), console.StandardError);
        }
    }

    [Test, DisplayName("renamed-environment/json-output-carries-the-fault")]
    public async ValueTask JsonOutputCarriesTheFault()
    {
        var console = new TestCommandConsole();
        var run = new Run();
        var variables = new Dictionary<string, string?> { [FormerDebug] = "1", [CommandOutputClassifier.EnvironmentVariableName] = "json" };
        AssertEx.Equal(CommandExitCodes.Validation, await App(console, run, variables).RunAsync(["run"]));
        AssertEx.True(!run.HandlerRan, "The handler ran although a former variable is set.");
        using JsonDocument frame = JsonDocument.Parse(console.StandardOutput);
        AssertEx.True(!frame.RootElement.GetProperty("success").GetBoolean());
        AssertEx.Equal(CommandExitCodes.Validation, frame.RootElement.GetProperty("exitCode").GetInt32());
        JsonElement fault = frame.RootElement.GetProperty("fault");
        AssertEx.Equal("RAXCLI7003", fault.GetProperty("code").GetString());
        Contains("renamed to RAX_COMMANDLINE_DEBUG", fault.GetProperty("message").GetString()!);
    }
}
