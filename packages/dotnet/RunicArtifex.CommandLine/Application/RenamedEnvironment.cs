using System;
using System.Linq;

namespace RunicArtifex.CommandLine;

/// <summary>
/// The old-name guard of the environment at run time (D079.25, D099.4: for one minor): <see cref="CommandApp"/> fails an
/// invocation with <c>RAXCLI7003</c>, exit code 2, before its options are bound, while a variable of a former name is set
/// and its new name is not, since Command Line reads only the new one. The names come from
/// <see cref="RenamedEnvironmentVariables"/>, which the build's guard uses too (generated from
/// <c>eng/rename/old-names.json</c>). Help, version, completion and parse errors never reach a command, so they are not
/// checked; neither is <see cref="Hosting.CommandLineHostingAdapter"/>, which reads only the variables its host captured.
/// </summary>
internal static class RenamedEnvironment
{
    /// <summary>The fault code, as the build reports a former name: <c>RAXCLI7003</c>.</summary>
    internal const string DiagnosticId = RenamedEnvironmentVariables.DiagnosticId;

    /// <summary>
    /// The fault message for the former names that <paramref name="read"/> finds set, or <see langword="null"/> when there
    /// is none. It names variables, never their values.
    /// </summary>
    internal static string? Message(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        (string Old, string New)[] found = RenamedEnvironmentVariables.FindSet(read);
        return found.Length switch
        {
            0 => null,
            1 => $"The environment variable {found[0].Old} is set, but it was renamed to {found[0].New}, and the former " +
                $"name no longer applies. Set {found[0].New} instead and remove {found[0].Old} from the environment.",
            _ => "Environment variables of former names are set, which were renamed and no longer apply: " +
                string.Join(", ", found.Select(name => $"{name.Old} (now {name.New})")) +
                ". Set the new names instead and remove the former ones from the environment.",
        };
    }

    /// <summary>The validation failure of an invocation that <see cref="CommandApp"/> found a former name for.</summary>
    internal static CommandOutcome<T>? Failure<T>(CommandExecutionRequest request) =>
        request.RenamedEnvironmentMessage is { } message
            ? CommandOutcome.Failure<T>(CommandExitCategory.Validation, new CommandFault(DiagnosticId, message))
            : null;
}
