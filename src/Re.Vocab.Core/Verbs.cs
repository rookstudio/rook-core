using System.Security.Cryptography;
using Re.Abi;
using Re.Kernel.Contracts;

namespace Re.Vocab.Core;

/// <summary>How honestly the platform can promise anything about a resource, computed from what a realm and an owner allow, never declared by hope.</summary>
public enum Custody
{
    /// <summary>The platform put it there and may change or remove it.</summary>
    Owned,

    /// <summary>Someone else owns it; the platform may mutate a declared subtree through a custodian, only with a restore recipe recorded first.</summary>
    Borrowed,

    /// <summary>Someone else owns it and the platform may only read; never deleted or rewritten.</summary>
    Foreign
}

/// <summary>How much can be verified about a resource, which bounds every promise built on it.</summary>
public enum Verification
{
    /// <summary>Bytes can be fingerprinted and compared exactly. Rollback and deduplication are real.</summary>
    ByteExact,

    /// <summary>Only a revision token is available (an ETag, a generation); drift is detectable, byte-level rollback is not.</summary>
    RevisionToken,

    /// <summary>Nothing can be verified. Every promise degrades to supervision and reporting.</summary>
    None
}

/// <summary>What the platform will and will not promise about one resource, derived from its custody
/// and verifiability; a surface must show the false cells rather than hide them.</summary>
public readonly record struct Promises(Custody Custody, Verification Verification)
{
    /// <summary>Whether the platform can put the bytes back exactly as they were.</summary>
    public bool ByteRollback => Custody is Custody.Owned && Verification is Verification.ByteExact;

    /// <summary>Whether the platform may delete it at all.</summary>
    public bool Deletable => Custody is Custody.Owned;

    /// <summary>Whether the platform can tell that someone else changed it.</summary>
    public bool DriftDetectable => Verification is not Verification.None;

    /// <summary>Whether bytes can be shared with another subject instead of copied.</summary>
    public bool Deduplicable => Verification is Verification.ByteExact;

    /// <summary>Why a promise is missing, in words a surface can show verbatim; null when everything this resource could promise, it does.</summary>
    public string? Caveat => (Custody, Verification) switch
    {
        (Custody.Foreign, _) =>
            "owned by someone else: readable, never deleted or rewritten by the platform",
        (_, Verification.None) =>
            "nothing about this can be verified: supervision and reporting only",
        (Custody.Borrowed, _) =>
            "borrowed: mutated only through a custodian, and only with a restore recipe",
        (_, Verification.RevisionToken) =>
            "only a revision token is available: drift is detectable, byte rollback is not",
        _ => null,
    };
}

/// <summary>What an ecosystem answers when asked to snapshot a subject; a partial answer with declared exclusions is legal and expected.</summary>
/// <param name="Targets">Opaque targets the snapshot covers.</param>
/// <param name="Promises">What can be promised about restoring it.</param>
/// <param name="Excluded">Targets deliberately left out, each with the reason a human should see.</param>
public sealed record SnapshotPlan(
    IReadOnlyList<string> Targets,
    Promises Promises,
    IReadOnlyList<(string Target, string Reason)> Excluded);

/// <summary>One generic enumeration request; the cursor is opaque to the platform.</summary>
public sealed record EnumerationRequest(string? Cursor = null, int Limit = 50);

/// <summary>One enumerated subject, independent of what the ecosystem calls it.</summary>
public sealed record EnumerationEntry(string Id, string DisplayName, string? Detail = null);

/// <summary>One page of subjects and an optional continuation cursor.</summary>
public sealed record EnumerationPage(
    IReadOnlyList<EnumerationEntry> Entries,
    string? NextCursor = null);

/// <summary>The <see cref="Aspects.Enumerable"/> verb: a kind can list its own subjects through one
/// platform command without contributing a game-specific parser.</summary>
public interface IEnumerableSubject
{
    /// <summary>Returns one bounded page for the selected kind.</summary>
    Task<EnumerationPage> EnumerateAsync(EnumerationRequest request, CancellationToken ct);
}

/// <summary>The <see cref="Aspects.Snapshotable"/> verb; a plugin bound here serves every conforming ecosystem, including later ones.</summary>
public interface ISnapshotable
{
    /// <summary>Describes what a snapshot of <paramref name="subject"/> would cover, without taking one; a surface shows the exclusions before anything is captured.</summary>
    Task<SnapshotPlan> DescribeAsync(EntityRef subject, CancellationToken ct);
}

/// <summary>How a launch asks for an identity. The platform never interprets an id; it only
/// distinguishes an explicit selection from the default and from an explicit anonymous run.</summary>
public enum LaunchIdentityMode
{
    /// <summary>Let the ecosystem use its selected/default identity.</summary>
    Default,

    /// <summary>Use exactly this ecosystem-defined identity.</summary>
    Named,

    /// <summary>Start without an identity even when one is selected.</summary>
    Anonymous,
}

/// <summary>A launch identity selection. <see cref="Id"/> is meaningful only for
/// <see cref="LaunchIdentityMode.Named"/>; an anonymous request never carries an id.</summary>
public sealed record LaunchIdentity(LaunchIdentityMode Mode, string? Id = null)
{
    /// <summary>The ecosystem's selected/default identity.</summary>
    public static LaunchIdentity Default { get; } = new(LaunchIdentityMode.Default);

    /// <summary>An explicit anonymous launch.</summary>
    public static LaunchIdentity Anonymous { get; } = new(LaunchIdentityMode.Anonymous);

    /// <summary>An explicit ecosystem-defined identity.</summary>
    public static LaunchIdentity Named(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new(LaunchIdentityMode.Named, id);
    }
}

/// <summary>Surface-supplied inputs for one launch. Values remain opaque to the platform; the
/// selected ecosystem validates and interprets them.</summary>
/// <param name="Identity">An optional identity selection; null means the ecosystem default.</param>
/// <param name="ExecutableTarget">An optional exact executable selected for this launch.</param>
/// <param name="Offline">Whether this launch must run without an online session; ecosystems that
/// have no offline mode ignore it. This is orthogonal to <see cref="Identity"/>: an offline launch
/// may still name a local profile.</param>
/// <param name="ServerAddress">An optional join address selected for this launch. Ecosystems that
/// have no network join use no part of it.</param>
/// <param name="ServerPort">The optional port paired with <paramref name="ServerAddress"/>.</param>
public sealed record LaunchRequest(
    LaunchIdentity? Identity = null,
    string? ExecutableTarget = null,
    bool Offline = false,
    string? ServerAddress = null,
    ushort? ServerPort = null);

/// <summary>The <see cref="Aspects.Launchable"/> verb.</summary>
public interface ILaunchable
{
    /// <summary>Describes how to start <paramref name="subject"/> for the supplied selections,
    /// including who will own the process.</summary>
    Task<LaunchDescription> DescribeAsync(
        EntityRef subject,
        LaunchRequest request,
        CancellationToken ct);

    /// <summary>Runs the ecosystem's launch pipeline through the platform's process boundary. The
    /// ecosystem decides how to assemble the invocation; only the supplied starter can create it.
    /// <paramref name="approved"/> is the description whose exact effects were approved.</summary>
    Task<ProcessOutcome> StartAsync(
        EntityRef subject,
        LaunchRequest request,
        LaunchDescription approved,
        IProcessStarter starter,
        CancellationToken ct);
}

/// <summary>How the launch boundary can observe the process. A supervised process is waited for;
/// a detached one is started and watched by pid; an external one belongs to another store.</summary>
public enum PlayTracking
{
    /// <summary>The platform waits for the process and records its exact duration.</summary>
    Supervised,

    /// <summary>The platform starts the process and a daemon watcher finalizes it.</summary>
    Detached,

    /// <summary>Another store owns the process; only imports or explicit reports apply.</summary>
    External,
}

/// <summary>The game metadata a launch boundary records for play-time statistics. A game module
/// supplies the instance it already resolved; the platform never guesses a game name.</summary>
public sealed record PlayDescriptor(
    string GameId,
    string? GameName = null,
    string? InstanceId = null,
    string? InstanceName = null,
    string? AccountId = null,
    string? Version = null,
    string? Loader = null,
    PlayTracking Tracking = PlayTracking.Supervised,
    bool NativeRichPresence = false);

/// <summary>How to start a subject; arguments carry secret references, never values — a reference is resolved at launch and never appears in a dry-run, plan, log or exported manifest.</summary>
/// <param name="Executable">Opaque target of the thing to run.</param>
/// <param name="Arguments">Argument templates; a <c>SecretRef</c> appears as a placeholder the kernel substitutes at launch, keeping tokens out of every diagnostic surface.</param>
/// <param name="WorkingArea">Opaque filesystem target used as the working directory.</param>
/// <param name="Areas">Filesystem targets keyed by the placeholders the process request will use.</param>
/// <param name="Secrets">The secret references this launch needs, by placeholder name.</param>
/// <param name="Ownership">Who will own the process.</param>
/// <param name="Caveat">What the platform cannot promise about this launch, shown verbatim.</param>
/// <param name="PreLaunch">Auxiliary processes to run, in order, before the main one; a non-zero exit aborts the launch before the main process starts.</param>
/// <param name="PostExit">Auxiliary processes to run, in order, after the main one has exited; run only when the main process actually started.</param>
/// <param name="Play">The game metadata a play-time surface records, or null when the module has none.</param>
public sealed record LaunchDescription(
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingArea,
    IReadOnlyDictionary<string, string> Areas,
    IReadOnlyDictionary<string, SecretRef> Secrets,
    ProcessOwnership Ownership,
    string? Caveat,
    IReadOnlyList<LaunchHook>? PreLaunch = null,
    IReadOnlyList<LaunchHook>? PostExit = null,
    PlayDescriptor? Play = null)
{
    /// <summary>Non-secret environment additions for the main process. A value may contain a
    /// placeholder naming a <see cref="Secrets"/> entry; the kernel resolves it only inside the
    /// process vault, so a token never appears in a preview, plan or log. The same dictionary is
    /// what the approved description carries into <c>ProcessSpec.Environment</c>; an ecosystem
    /// must not rebuild it in <see cref="ILaunchable.StartAsync"/>.</summary>
    public IReadOnlyDictionary<string, string> Environment { get; init; } =
        new Dictionary<string, string>(StringComparer.Ordinal);
}

/// <summary>An auxiliary process a launch runs around the main one — a pre-launch or post-exit
/// hook — declared up front as a fully tokenized invocation the platform supervises and journals
/// exactly like the main process, never as a shell string the kernel runs blind. It deliberately
/// carries no secrets: a hook is the person's own command, and the launch's credentials must not
/// reach it.</summary>
/// <param name="Label">A human name for this hook, shown in consent text and diagnostics.</param>
/// <param name="Executable">Opaque target of the executable to start (an interpreter such as a shell, or any program).</param>
/// <param name="Arguments">Argument tokens, in order; the whole command, already split, never a string the kernel splits.</param>
/// <param name="WorkingArea">Opaque filesystem target used as the working directory.</param>
/// <param name="Areas">Filesystem targets keyed by the placeholders the arguments or environment use; empty when the command names none.</param>
/// <param name="Environment">Environment additions for the hook process, by variable name.</param>
public sealed record LaunchHook(
    string Label,
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingArea,
    IReadOnlyDictionary<string, string> Areas,
    IReadOnlyDictionary<string, string> Environment);

/// <summary>The <see cref="Aspects.Presentable"/> verb: settings as data, so one schema drives a GUI form and a CLI flag set alike (ADR 0004).</summary>
public interface IPresentable
{
    /// <summary>Describes the settings of <paramref name="subject"/> as fields, in display order.</summary>
    Task<IReadOnlyList<SettingField>> DescribeAsync(EntityRef subject, CancellationToken ct);
}

/// <summary>One editable setting, described rather than drawn.</summary>
/// <param name="Name">Stable field name.</param>
/// <param name="Type">Wire shape: <c>string</c>, <c>int</c>, <c>bool</c>, <c>enum</c>.</param>
/// <param name="Label">Localization key or literal for a human.</param>
/// <param name="Default">Default as text, or null when there is none.</param>
/// <param name="Choices">Allowed values for an enum field.</param>
/// <param name="ReadOnly">Whether a surface must show it without offering to change it.</param>
public sealed record SettingField(
    string Name,
    string Type,
    string Label,
    string? Default,
    IReadOnlyList<string>? Choices,
    bool ReadOnly);

/// <summary>One labelled value in a presented result.</summary>
/// <param name="Label">Localization key or literal for a human.</param>
/// <param name="Value">The value as text, or null for "not set".</param>
public readonly record struct ResultField(string Label, string? Value);

/// <summary>A command result that describes how to present itself as data; a surface renders the fields and the result never draws (ADR 0004, invariant 8).</summary>
public interface IPresentableResult
{
    /// <summary>The fields to show, in display order.</summary>
    IReadOnlyList<ResultField> Describe();
}

/// <summary>A command result that says whether what was asked for actually happened; a surface turns that one bit into the process exit code, so a script can branch on it.</summary>
/// <remarks>
/// <para>Deliberately separate from <see cref="IPresentableResult"/>: a result can be worth drawing
/// without being able to fail (a listing), and a result can report failure without drawing itself
/// (a machine-readable run). A result implementing neither is a success, which is what every
/// read-only command is, so nothing has to opt in to being fine.</para>
/// <para>It carries no message. What went wrong is already in the result's own fields, and a second
/// place to say it is a second place for the two to disagree.</para>
/// </remarks>
public interface ICommandOutcome
{
    /// <summary>Whether the command achieved what it was asked to achieve. A refusal the caller can
    /// act on - a consent gate that was not opened - is not a failure; something that ran and did
    /// not work is.</summary>
    bool Succeeded { get; }
}

/// <summary>One step an ecosystem wants applied, paired with the fingerprints it promises afterwards; without a promise a step gets no post-check, no skip-when-satisfied and no adoption after a crash.</summary>
/// <param name="Step">The step envelope, its payload opaque to the platform.</param>
/// <param name="Expected">Promised fingerprints, keyed by effect target.</param>
public sealed record PlannedStep(
    StepEnvelope Step,
    IReadOnlyDictionary<string, string> Expected);

/// <summary>How a promise is spelled: <c>algorithm:hex</c>, lower case. A promise computed from
/// bytes in hand and one copied out of a publisher's manifest are then the same kind of token, and
/// the post-check comparing them is a string comparison over a self-describing address. Every
/// ecosystem spelling this itself is how a platform ends up comparing two things that were never
/// comparable and calling the difference corruption.</summary>
public static class Promise
{
    /// <summary>The promise for content the planner already holds.</summary>
    /// <param name="content">The exact bytes the step will place.</param>
    public static string Of(ReadOnlySpan<byte> content) =>
        Published("sha256", Convert.ToHexStringLower(SHA256.HashData(content)));

    /// <summary>The promise for content a publisher already named, so a plan can be verified
    /// against the digest its source published rather than one the platform invented.</summary>
    /// <param name="algorithm">The publisher's hash name, e.g. <c>sha1</c>.</param>
    /// <param name="hex">The published digest, in any case.</param>
    public static string Published(string algorithm, string hex) =>
        $"{algorithm.ToLowerInvariant()}:{hex.ToLowerInvariant()}";
}

/// <summary>The <see cref="Aspects.Reconcilable"/> verb: an ecosystem states what it wants as steps; the platform decides when, in what order and whether at all.</summary>
public interface IReconcilable
{
    /// <summary>Describes the steps that would bring <paramref name="subject"/> to its desired state, in dependency order; called before apply and again on retry, so it must be a pure function of the desired state, not of prior progress.</summary>
    Task<IReadOnlyList<PlannedStep>> PlanAsync(EntityRef subject, CancellationToken ct);
}
