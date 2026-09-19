using Re.Abi;

namespace Re.Vocab.Core;

/// <summary>Names a verb a subject kind may opt into; a string rather than an enum, so the vocabulary grows by publishing a package, not by changing a frozen type.</summary>
/// <param name="Value">Stable aspect id, e.g. <c>re.vocab/launchable@1</c>.</param>
public readonly record struct AspectId(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>The aspects the platform itself understands; claiming an aspect buys its platform behaviour, and claiming none is degradation, never failure.</summary>
public static class Aspects
{
    /// <summary>Can be started and supervised: library entry, launch, session accounting, exit codes, hooks and one "why did this not start" screen.</summary>
    public static readonly AspectId Launchable = new("re.vocab/launchable@1");

    /// <summary>Has a desired state that can be converged: dry-run, drift detection, resumable apply, rollback to a stage boundary, single-target repair.</summary>
    public static readonly AspectId Reconcilable = new("re.vocab/reconcilable@1");

    /// <summary>Can be captured and restored: snapshots before something risky, and cross-game backup by third-party plugins.</summary>
    public static readonly AspectId Snapshotable = new("re.vocab/snapshotable@1");

    /// <summary>Can describe its own settings as data: one schema drives a GUI settings screen and CLI flags alike.</summary>
    public static readonly AspectId Presentable = new("re.vocab/presentable@1");

    /// <summary>Can list what is inside it, a page at a time, at any scale.</summary>
    public static readonly AspectId Enumerable = new("re.vocab/enumerable@1");
}

/// <summary>What an ecosystem says about one of its own kinds of subject; the platform routes on the claim and never learns what the kind means.</summary>
/// <param name="Kind">The ecosystem's own name for this kind, e.g. <c>eco:acme/profile</c>; opaque to the platform.</param>
/// <param name="Aspects">The verbs this kind answers; a claimed verb must have a contribution behind it, checked at resolve rather than at use.</param>
/// <param name="DisplayName">What a human should see; a localization key or a literal.</param>
public sealed record SubjectKindDeclaration(
    string Kind,
    IReadOnlyList<AspectId> Aspects,
    string DisplayName);

/// <summary>Where ecosystems declare their kinds and where third parties bind to verbs; static declarations only, no implementation (§12.3).</summary>
public static class VocabularyPoints
{
    /// <summary>Every subject kind the platform knows, one contribution per kind; only the aspect list is read.</summary>
    public static readonly ExtensionPointId SubjectKinds = new("re.vocab/subject-kinds");

    /// <summary>Implementations of a verb, contributed per subject kind; a plugin bound here serves every ecosystem that claims the verb, including later ones.</summary>
    public static readonly ExtensionPointId AspectProviders = new("re.vocab/aspect-providers");

    /// <summary>Where each ecosystem needs to reach outside the machine, one contribution per prefix; read to ask for consent, and again to grant it. Declaring a source buys nothing on its own - a surface still has to be told yes.</summary>
    public static readonly ExtensionPointId Sources = new("re.vocab/sources");

    /// <summary>Providers of subject-specific writable roots and protected subtrees; surfaces resolve these declarations instead of inventing storage layouts.</summary>
    public static readonly ExtensionPointId StorageBoundaries = new("re.vocab/storage-boundaries");
}
