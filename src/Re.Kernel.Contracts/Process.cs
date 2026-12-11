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
/// <param name="Censor">Replacement text keyed by the literal to redact in captured output.</param>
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
    /// <summary>Whether inherited environment variables are limited to the platform allowlist.
    /// Defaults to true. Explicit additions are applied separately and are not inheritance.</summary>
    public bool ScrubSensitiveEnvironment { get; init; } = true;

    private bool PrintMembers(System.Text.StringBuilder builder)
    {
        builder.Append("Arguments = [redacted], Environment = [redacted], Secrets = [redacted], Censor = [redacted]");
        return true;
    }
}

/// <summary>Decides which environment variable names must not be inherited implicitly by a child.
/// Unknown names require an explicit projection in the process request.</summary>
public static class SensitiveEnvironment
{
    private static readonly HashSet<string> Inheritable = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
    {
        "PATH", "HOME", "USER", "LOGNAME", "SHELL", "TMPDIR", "TMP", "TEMP", "TERM",
        "LANG", "LANGUAGE", "LC_ALL", "LC_CTYPE", "LC_MESSAGES", "LC_NUMERIC", "LC_TIME",
        "DISPLAY", "WAYLAND_DISPLAY", "XAUTHORITY", "DBUS_SESSION_BUS_ADDRESS", "XDG_RUNTIME_DIR",
        "XDG_CONFIG_HOME", "XDG_DATA_HOME", "XDG_CACHE_HOME", "XDG_STATE_HOME", "XDG_DATA_DIRS",
        "XDG_CONFIG_DIRS", "XDG_CURRENT_DESKTOP", "XDG_SESSION_TYPE",
        "SystemRoot", "SystemDrive", "ComSpec", "WINDIR", "USERPROFILE", "USERNAME",
        "APPDATA", "LOCALAPPDATA", "ProgramData", "ProgramFiles", "ProgramFiles(x86)",
    };

    /// <summary>True when a name is not approved for implicit inheritance.</summary>
    public static bool IsSensitive(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return !Inheritable.Contains(name);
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

    private bool PrintMembers(System.Text.StringBuilder builder)
    {
        builder.Append("Arguments = [redacted], Environment = [redacted], Censor = [redacted]");
        return true;
    }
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
