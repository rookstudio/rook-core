using Microsoft.Extensions.Logging;

namespace Re.Abi;

/// <summary>The unit of invocable behavior a plugin registers; <c>TIn</c>/<c>TOut</c> must be serializable records, and the surface derives from the command contract package.</summary>
public interface ICommand<TIn, TOut>
{
    /// <summary>Handles <paramref name="input"/> and returns the result.</summary>
    Task<TOut> HandleAsync(TIn input, IExecutionContext context, CancellationToken ct);
}

/// <summary>How a surface should execute a command. This is presentation and routing metadata,
/// never an authorization decision: the command still enforces its own consent flags.</summary>
public enum CommandExecution
{
    /// <summary>Short-lived; a surface may run it synchronously and show the result card.</summary>
    Standard,

    /// <summary>Reads state without a durable effect; safe to refresh a surface after it finishes.</summary>
    ReadOnly,

    /// <summary>May run for a long time; a surface should stream it as an operation.</summary>
    LongRunning,

    /// <summary>Hands off to an external process or store; the command may finish while the
    /// external work continues.</summary>
    ExternalHandoff,
}

/// <summary>Declares a command's stable id, summary and stability.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class CommandAttribute : Attribute
{
    /// <summary>Declares a command with <paramref name="id"/>.</summary>
    public CommandAttribute(string id)
    {
        Id = id;
    }

    /// <summary>The command's stable id.</summary>
    public string Id { get; }

    /// <summary>Human-readable one-liner for help surfaces.</summary>
    public string? Summary { get; set; }

    /// <summary>A fuller description for help surfaces, shown where there is room for more than the
    /// one-line <see cref="Summary"/>; a surface that has only room for one line falls back to it.</summary>
    public string? Description { get; set; }

    /// <summary>Example invocations for help surfaces, each a complete command line a person could
    /// run; shown in the order given. Null or empty when the command offers none.</summary>
    public string[]? Examples { get; set; }

    /// <summary>Maturity of the command.</summary>
    public Stability Stability { get; set; } = Stability.Stable;

    /// <summary>How a GUI should route this command. Defaults to a short synchronous run.</summary>
    public CommandExecution Execution { get; set; } = CommandExecution.Standard;

    /// <summary>The stable id of a read-only command a surface can run first to show the effects,
    /// sources or bytes a consent flag would authorize. The preflight is not an authorization
    /// check and does not replace the command's own flags; it is a machine-discoverable evidence
    /// seam for generated forms.</summary>
    public string? Preflight { get; set; }

    /// <summary>Whether help and completion list this command. A hidden command still routes and
    /// executes; it is omitted from ordinary help and suggestions, exactly like Respect's hidden
    /// command visibility.</summary>
    public CommandVisibility Visibility { get; set; } = CommandVisibility.Normal;
}

/// <summary>Declares the concrete type a command returns in its machine result payload. The host
/// carries only <c>Type.Name</c> into the command catalog, so a surface can pick a renderer
/// without a central game list, while the compiler keeps the declared name tied to the type.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class PayloadAttribute : Attribute
{
    /// <summary>Declares <paramref name="payloadType"/> as this command's machine payload.</summary>
    public PayloadAttribute(Type payloadType)
    {
        PayloadType = payloadType ?? throw new ArgumentNullException(nameof(payloadType));
    }

    /// <summary>The payload record type.</summary>
    public Type PayloadType { get; }
}

/// <summary>How visible a command is in help and shell completion. Routing never changes: a
/// hidden command still executes when named explicitly.</summary>
public enum CommandVisibility
{
    /// <summary>Listed in help and completion.</summary>
    Normal,

    /// <summary>Routable but omitted from ordinary help and suggestions.</summary>
    Hidden,

    /// <summary>Routable and listed with a deprecation notice.</summary>
    Deprecated,
}

/// <summary>Binds the tail after <c>--</c> to a <c>string[]</c> input property. The command
/// declaration does not expose a normal parameter for it: the tokens are deliberately opaque and
/// are forwarded to another tool, such as a launcher handoff. Exactly one such property is allowed
/// per input record.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PassthroughAttribute : Attribute
{
}

/// <summary>Maturity of a command.</summary>
public enum Stability
{
    /// <summary>May change without notice.</summary>
    Experimental,

    /// <summary>Stable contract.</summary>
    Stable,

    /// <summary>Scheduled for removal.</summary>
    Deprecated
}

/// <summary>Context handed to a command (and to hook invocations).</summary>
public interface IExecutionContext
{
    /// <summary>The plugin that invoked this command/hook.</summary>
    PluginId Caller { get; }

    /// <summary>Logger bound to the caller.</summary>
    ILogger Log { get; }

    /// <summary>The platform background-job runner.</summary>
    IJobs Jobs { get; }

    /// <summary>Prompt intents for interactive input.</summary>
    IPrompt Prompt { get; }

    /// <summary>Whether a surface can actually ask the caller a question. A GUI supplies a prompt
    /// that reports true even when the process has no terminal; the headless fallback reports false
    /// so a redirected or automated run never blocks. Product code checks this instead of probing
    /// <c>Console</c> itself, which would make a graphical host look headless.</summary>
    bool CanPrompt => Prompt.IsInteractive;

    /// <summary>The caller's private container.</summary>
    IServiceProvider Services { get; }
}

/// <summary>Intents, not rendering: a plugin says WHAT to ask; the host decides HOW.</summary>
public interface IPrompt
{
    /// <summary>Whether this prompt can ask a person. The default is true for a surface-provided
    /// prompt; a terminal implementation narrows it when stdin is redirected and the headless
    /// fallback always answers false.</summary>
    bool IsInteractive => true;

    /// <summary>Asks a yes/no question.</summary>
    Task<bool> ConfirmAsync(string question, bool defaultValue = false, CancellationToken ct = default);

    /// <summary>Asks for a free-form value.</summary>
    Task<string?> AskAsync(string label, string? defaultValue = null, CancellationToken ct = default);

    /// <summary>Asks for a value that must not be echoed or stored in transcript logs. A terminal
    /// masks the input; a machine bridge names the request <c>secret</c> so the surface can obscure
    /// it. The returned value is still the caller's responsibility to keep out of logs.</summary>
    Task<string?> AskSecretAsync(
        string label, string? defaultValue = null, CancellationToken ct = default);

    /// <summary>Asks to pick one of <paramref name="options"/>; returns its index or null.</summary>
    Task<int?> SelectAsync(string label, IReadOnlyList<string> options, CancellationToken ct = default);

    /// <summary>Shows read-only lines.</summary>
    Task ShowAsync(string title, IReadOnlyList<string> lines, CancellationToken ct = default);
}