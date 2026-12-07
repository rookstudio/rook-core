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
/// <param name="SessionId">The durable managed-session id when the child was started through a
/// <see cref="IManagedProcessHost"/>; null for a supervised or plain detached start.</param>
public sealed record ProcessOutcome(
    bool Started,
    bool Successful,
    int? ExitCode,
    string? StandardOutput,
    string? StandardError,
    string? Error,
    TimeSpan Duration,
    int? ProcessId = null,
    DateTimeOffset? ProcessStartedAt = null,
    string? SessionId = null);

/// <summary>A process boundary supplied by the platform to contributed code. The implementation owns
/// authorization, journalling and the actual start; callers can only submit one tokenized request.</summary>
public interface IProcessStarter
{
    /// <summary>Requests one process invocation and returns its typed outcome.</summary>
    Task<ProcessOutcome> StartAsync(ProcessSpec spec, CancellationToken ct);
}

/// <summary>A detached process request handed to a durable managed-session host. Arguments and
/// environment values are live values, not persisted state: the host starts the child and records
/// only the facts a later process needs to find, read and stop it.</summary>
/// <param name="Executable">Opaque target of the executable to start.</param>
/// <param name="Arguments">Argument tokens, in order, with resolved secret values.</param>
/// <param name="WorkingArea">The child's working directory.</param>
/// <param name="Environment">Environment additions, with resolved secret values.</param>
public sealed record ManagedProcessSpec(
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingArea,
    IReadOnlyDictionary<string, string> Environment)
{
    /// <summary>Literal values replaced in captured output, keyed by the literal.</summary>
    public IReadOnlyDictionary<string, string> Censor { get; init; } =
        new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Whether inherited credential-shaped variables are removed. Defaults to true.</summary>
    public bool ScrubSensitiveEnvironment { get; init; } = true;
}

/// <summary>A point-in-time view of one managed process session. It carries no arguments,
/// environment or secret values, so it can be written to disk and read by another process.</summary>
/// <param name="SessionId">Stable session id, unique within the log directory.</param>
/// <param name="ProcessId">The OS process id, or null when the process never started.</param>
/// <param name="Running">Whether the process is still running.</param>
/// <param name="ExitCode">Exit code after exit, or null while running or when unknown.</param>
/// <param name="OutputPath">The captured combined stdout/stderr log, or null when unavailable.</param>
/// <param name="StartedAt">When the session was created.</param>
/// <param name="Error">Why the process did not start or complete normally.</param>
/// <param name="ProcessStartedAt">The OS process start time, used to reject a reused pid.</param>
public sealed record ManagedProcessStatus(
    string SessionId,
    int? ProcessId,
    bool Running,
    int? ExitCode,
    string? OutputPath,
    DateTimeOffset StartedAt,
    string? Error,
    DateTimeOffset? ProcessStartedAt = null);

/// <summary>The durable managed-session seam: start a detached process once, then find, read and
/// stop it by id from any process sharing the log directory. It is domain-agnostic and records no
/// arguments, environment or secret values.</summary>
public interface IManagedProcessHost
{
    /// <summary>Starts one process and returns its observable session without waiting for exit.</summary>
    Task<ManagedProcessStatus> StartAsync(
        ManagedProcessSpec spec, CancellationToken ct = default);

    /// <summary>Every live and retained session, including sessions adopted from another process.</summary>
    IReadOnlyList<ManagedProcessStatus> List();

    /// <summary>One live or retained session by id, or null for an unknown id.</summary>
    ManagedProcessStatus? Find(string id);

    /// <summary>Terminates the session's process tree and waits for it to exit.</summary>
    Task StopAsync(string id, CancellationToken ct = default);

    /// <summary>Reads a bounded tail of the captured output.</summary>
    Task<string> ReadOutputAsync(
        string id, int maxChars = 64 * 1024, CancellationToken ct = default);
}
