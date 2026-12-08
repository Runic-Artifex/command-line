namespace RunicArtifex.CommandLine.Processes;

/// <summary>Defines stable process fault identities in the reserved CLI range.</summary>
/// <remarks>Open: a later minor release may add codes, so handle an unknown code like any other fault.</remarks>
public static class ProcessFaultCodes
{
    /// <summary>The executable policy rejected an executable identity.</summary>
    public const string ExecutableRejected = "RAXCLI6001";

    /// <summary>The executable policy rejected a working directory.</summary>
    public const string WorkingDirectoryRejected = "RAXCLI6002";

    /// <summary>The executable policy returned an invalid decision.</summary>
    public const string InvalidPolicyDecision = "RAXCLI6003";

    /// <summary>The executable policy could not evaluate a request safely.</summary>
    public const string PolicyEvaluationFailed = "RAXCLI6004";

    /// <summary>The operating system could not start the child.</summary>
    public const string StartFailed = "RAXCLI6005";

    /// <summary>The started process lifecycle could not be observed safely.</summary>
    public const string ExecutionFailed = "RAXCLI6006";

    /// <summary>A Windows batch file was requested without explicit opt-in.</summary>
    public const string BatchFileRejected = "RAXCLI6007";

    /// <summary>A Windows batch file path or argument contains a cmd.exe metacharacter.</summary>
    public const string BatchFileArgumentRejected = "RAXCLI6008";

    /// <summary>The output handler threw; the runner terminated the child.</summary>
    public const string OutputHandlerFailed = "RAXCLI6009";

    /// <summary>The execution timeout elapsed. Reported by <see cref="ProcessResult.EnsureCompleted"/>.</summary>
    public const string TimedOut = "RAXCLI6010";

    /// <summary>
    /// Captured output is incomplete: truncated at its limit, or cut off after the drain grace period. Reported by
    /// <see cref="ProcessResult.EnsureCompleted"/>.
    /// </summary>
    public const string OutputIncomplete = "RAXCLI6011";
}
