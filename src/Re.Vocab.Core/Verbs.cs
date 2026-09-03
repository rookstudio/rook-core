using Re.Abi;
using Re.Kernel.Contracts;

namespace Re.Vocab.Core;

/// <summary>How honestly the platform can promise anything about a resource. Computed from what a
/// realm and an owner actually allow, never declared by hope — so an empty cell is a property of the
/// type rather than a quality of the implementation, and a surface can show it BEFORE a user commits.</summary>
public enum Custody
{
    /// <summary>The platform put it there and may change or remove it.</summary>
    Owned,

    /// <summary>Someone else owns it; the platform may mutate a declared subtree through a custodian,
    /// and only with a restore recipe recorded first.</summary>
    Borrowed,

    /// <summary>Someone else owns it and the platform may only read. Never deleted, never rewritten —
    /// an install laid down by another tool is adopted, not annexed.</summary>
    Foreign
}

/// <summary>How much can be verified about a resource, which bounds every promise built on it.</summary>
public enum Verification
{
    /// <summary>Bytes can be fingerprinted and compared exactly. Rollback and deduplication are real.</summary>
    ByteExact,

    /// <summary>Only a revision token is available (an ETag, a generation). Drift is detectable;
    /// byte-level rollback is not.</summary>
    RevisionToken,

    /// <summary>Nothing can be verified. Every promise degrades to supervision and reporting.</summary>
    None
}

/// <summary>What the platform will and will not promise about one resource, derived from its custody
/// and its verifiability. A surface that hides the false cells destroys the whole point of computing
/// them, which is why this record is data and not a comment.</summary>
/// <param name="Custody">Who owns the bytes.</param>
/// <param name="Verification">How much can be checked.</param>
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

    /// <summary>Why a promise is missing, in words a surface can show verbatim. Empty when everything
    /// this resource could promise, it does.</summary>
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

/// <summary>What an ecosystem answers when asked to snapshot a subject. Deliberately allows an honest
/// partial answer: a game whose payload is foreign can capture its own overlay and SAY that the
/// payload is not included, which is more useful than refusing and far more honest than implying a
/// complete backup.</summary>
/// <param name="Targets">Opaque targets the snapshot covers.</param>
/// <param name="Promises">What can be promised about restoring it.</param>
/// <param name="Excluded">Targets deliberately left out, each with the reason a human should see.</param>
public sealed record SnapshotPlan(
    IReadOnlyList<string> Targets,
    Promises Promises,
    IReadOnlyList<(string Target, string Reason)> Excluded);

/// <summary>The <see cref="Aspects.Snapshotable"/> verb. A third-party backup plugin binds to THIS and
/// serves every conforming ecosystem, including ones published after it was written — without ever
/// naming a game.</summary>
public interface ISnapshotable
{
    /// <summary>Describes what a snapshot of <paramref name="subject"/> would cover, without taking
    /// one. A surface shows this, including the exclusions, before anything is captured.</summary>
    /// <param name="subject">The subject to describe.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>What would be captured, and what would not.</returns>
    Task<SnapshotPlan> DescribeAsync(EntityRef subject, CancellationToken ct);
}

/// <summary>The <see cref="Aspects.Launchable"/> verb.</summary>
public interface ILaunchable
{
    /// <summary>Describes how to start <paramref name="subject"/>.</summary>
    /// <param name="subject">What to start.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The launch description, including who will own the process.</returns>
    Task<LaunchDescription> DescribeAsync(EntityRef subject, CancellationToken ct);
}

/// <summary>Who ends up owning a started process, which decides how much the platform can honestly
/// report about it.</summary>
public enum ProcessOwnership
{
    /// <summary>The platform started it and supervises it: exit code, logs, crash capture.</summary>
    Platform,

    /// <summary>Control was handed to a foreign owner (a store client, a DRM runtime). It starts, but
    /// telemetry is approximate and the platform says so rather than inventing precision.</summary>
    Handoff,

    /// <summary>Deliberately detached: it outlives the platform and is not supervised.</summary>
    Detached
}

/// <summary>How to start a subject. Arguments carry secret REFERENCES, never secret values: a
/// reference is resolved at the moment of launch and never appears in a dry-run, a plan, a log or an
/// exported manifest.</summary>
/// <param name="Executable">Opaque target of the thing to run.</param>
/// <param name="Arguments">Argument templates. A <c>SecretRef</c> appears here as a placeholder the
/// kernel substitutes at launch, which is what keeps a token out of every diagnostic surface.</param>
/// <param name="Secrets">The secret references this launch needs, by placeholder name.</param>
/// <param name="Ownership">Who will own the process.</param>
/// <param name="Caveat">What the platform cannot promise about this launch, shown verbatim.</param>
public sealed record LaunchDescription(
    string Executable,
    IReadOnlyList<string> Arguments,
    IReadOnlyDictionary<string, SecretRef> Secrets,
    ProcessOwnership Ownership,
    string? Caveat);

/// <summary>The <see cref="Aspects.Presentable"/> verb: settings as data, so one schema drives a GUI
/// form and a CLI flag set alike (ADR 0004).</summary>
public interface IPresentable
{
    /// <summary>Describes the settings of <paramref name="subject"/> as fields.</summary>
    /// <param name="subject">The subject to describe.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>Its fields, in display order.</returns>
    Task<IReadOnlyList<SettingField>> DescribeAsync(EntityRef subject, CancellationToken ct);
}

/// <summary>One editable setting, described rather than drawn.</summary>
/// <param name="Name">Stable field name.</param>
/// <param name="Type">Wire shape: <c>string</c>, <c>int</c>, <c>bool</c>, <c>enum</c>.</param>
/// <param name="Label">Localization key or literal for a human.</param>
/// <param name="Default">Default as text, or null when there is none.</param>
/// <param name="Choices">Allowed values for an enum field.</param>
/// <param name="ReadOnly">Whether a surface must show it without offering to change it — the honest
/// way to display something owned by someone else.</param>
public sealed record SettingField(
    string Name,
    string Type,
    string Label,
    string? Default,
    IReadOnlyList<string>? Choices,
    bool ReadOnly);

/// <summary>One labelled value in a presented result.</summary>
/// <param name="Label">Localization key or literal for a human.</param>
/// <param name="Value">The value as text, or null for "not set", which a surface shows as such.</param>
public readonly record struct ResultField(string Label, string? Value);

/// <summary>A command result that describes how to present itself — as DATA. A surface turns the
/// fields into a table, a form, or JSON; the result never draws.
///
/// <para>This is what replaced plugins registering renderers (ADR 0004). A plugin that draws is bound
/// to one surface, and the moment it is, a feature can exist in a GUI and nowhere else — which
/// invariant 8 forbids. Describing instead of drawing costs a plugin author a few lines and buys
/// every surface at once, including ones that do not exist yet.</para></summary>
public interface IPresentableResult
{
    /// <summary>The fields to show, in display order.</summary>
    /// <returns>Labelled values.</returns>
    IReadOnlyList<ResultField> Describe();
}

/// <summary>One step an ecosystem wants applied, paired with what it promises the world will look
/// like afterwards. The promise is not decoration: without it a step cannot be post-checked, cannot be
/// skipped when already satisfied, and cannot be adopted after a crash — so an ecosystem that declines
/// to promise gets no idempotence and no recovery, and the platform says so rather than pretending.</summary>
/// <param name="Step">The step envelope, its payload opaque to the platform.</param>
/// <param name="Expected">Promised fingerprints, keyed by effect target.</param>
public sealed record PlannedStep(
    StepEnvelope Step,
    IReadOnlyDictionary<string, string> Expected);

/// <summary>The <see cref="Aspects.Reconcilable"/> verb: an ecosystem states what it wants as steps,
/// and the platform decides when, in what order and whether at all.
///
/// <para>The ecosystem does not act. It describes — which is the whole reason dry-run, resumption,
/// rollback and idempotence exist at all: none of them is possible over a script, and all of them
/// come free over a declaration.</para></summary>
public interface IReconcilable
{
    /// <summary>Describes the steps that would bring <paramref name="subject"/> to its desired state.
    /// Called before anything is applied, and called again on a retry — so it must be a pure function
    /// of the desired state, not of how far a previous attempt got.</summary>
    /// <param name="subject">The subject to converge.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The steps and their promises, in dependency order.</returns>
    Task<IReadOnlyList<PlannedStep>> PlanAsync(EntityRef subject, CancellationToken ct);
}
