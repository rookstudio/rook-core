using Re.Abi;

namespace Re.Kernel.Contracts;

/// <summary>A process invocation as tokens, never as a shell command. Paths and argument meanings
/// stay opaque to the kernel; it checks only the declared process and filesystem effects.</summary>
/// <param name="Executable">Opaque target of the executable to start.</param>
/// <param name="Arguments">Argument tokens, in order.</param>
/// <param name="WorkingArea">Opaque filesystem target used as the child's working directory.</param>
/// <param name="Areas">Filesystem targets keyed by placeholders in arguments or environment values;
/// the platform resolves them only after the corresponding read rights have been checked.</param>
/// <param name="Environment">Environment additions, by variable name.</param>
/// <param name="Secrets">Secret references keyed by placeholders in arguments or environment values;
/// values exist only inside the vault callback that starts and supervises the child.</param>
/// <param name="WaitForExit">Whether the child is supervised through exit.</param>
/// <param name="Censor">Literal values to replace in captured output, by replacement text.</param>
/// <param name="Ownership">Whether the platform supervises the child or intentionally hands it off.</param>
public sealed record ProcessSpec(
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingArea,
    IReadOnlyDictionary<string, string> Areas,
    IReadOnlyDictionary<string, string> Environment,
    IReadOnlyDictionary<string, SecretRef> Secrets,
    bool WaitForExit,
    IReadOnlyDictionary<string, string> Censor,
    ProcessOwnership Ownership)
{
    /// <summary>Whether inherited environment variables whose names look like credentials are
    /// removed before <see cref="Environment"/> is applied. Defaults to true so a launcher secret
    /// cannot leak into a game just because it was present in the caller's shell. A variable the
    /// request names explicitly is always kept: that is a deliberate projection, not inheritance.</summary>
    public bool ScrubSensitiveEnvironment { get; init; } = true;
}

/// <summary>The one place that decides which inherited environment variable names are treated as
/// credentials. The check is deliberately name-based and conservative: a process must opt in by
/// naming the variable in its request, which is exactly the explicit-projection path.</summary>
public static class SensitiveEnvironment
{
    private static readonly string[] Markers =
    [
        "PASSWORD", "PASSWD", "SECRET", "TOKEN", "CREDENTIAL", "API_KEY",
        "APIKEY", "PRIVATE_KEY", "ACCESS_KEY", "AUTH_KEY",
    ];

    /// <summary>True when a variable name carries a credential-shaped marker.</summary>
    public static bool IsSensitive(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        foreach (var marker in Markers)
            if (name.Contains(marker, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}

/// <summary>Who owns a process after it starts.</summary>
public enum ProcessOwnership
{
    /// <summary>The platform supervises it through exit.</summary>
    Platform,

    /// <summary>Control is deliberately handed to another owner.</summary>
    Handoff,

    /// <summary>The child deliberately outlives the platform.</summary>
    Detached
}

/// <summary>One typed conclusion for a process start request.</summary>
/// <param name="Started">Whether a child process was created.</param>
/// <param name="Successful">Exit zero for a supervised child, or a successful detached start.</param>
/// <param name="ExitCode">Observed exit code; null when detached or never started.</param>
/// <param name="StandardOutput">Bounded, censored tail of stdout; null when detached.</param>
/// <param name="StandardError">Bounded, censored tail of stderr; null when detached.</param>
/// <param name="Error">Why the child did not start or complete normally.</param>
/// <param name="Duration">Observed wall-clock duration.</param>
/// <param name="ProcessId">The OS process id when the child started, or null when no child exists.</param>
/// <param name="ProcessStartedAt">The OS process start time when available, used to reject a reused pid.</param>
public sealed record ProcessOutcome(
    bool Started,
    bool Successful,
    int? ExitCode,
    string? StandardOutput,
    string? StandardError,
    string? Error,
    TimeSpan Duration,
    int? ProcessId = null,
    DateTimeOffset? ProcessStartedAt = null);

/// <summary>A process boundary supplied by the platform to contributed code. The implementation owns
/// authorization, journalling and the actual start; callers can only submit one tokenized request.</summary>
public interface IProcessStarter
{
    /// <summary>Requests one process invocation and returns its typed outcome.</summary>
    Task<ProcessOutcome> StartAsync(ProcessSpec spec, CancellationToken ct);
}
