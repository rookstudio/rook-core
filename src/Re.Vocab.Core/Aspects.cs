using Re.Abi;

namespace Re.Vocab.Core;

/// <summary>Names a verb a subject kind may opt into. A vocabulary of VERBS, not nouns: the platform
/// has no shared idea of what a game, a profile or a piece of content is, and cross-game reach comes
/// entirely from the fact that unrelated ecosystems answer the same verbs.
///
/// <para>A string and not an enum, because the vocabulary grows by publishing a package and not by
/// changing a frozen type. The five below are the ones the platform itself can act on; a vocabulary
/// owner may publish more.</para></summary>
/// <param name="Value">Stable aspect id, e.g. <c>re.vocab/launchable@1</c>.</param>
public readonly record struct AspectId(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>The aspects the platform itself understands. An ecosystem claims the ones it can honestly
/// answer and gets the corresponding platform behaviour for free; claiming none is legal and means the
/// subject is listed and nothing more. Not claiming an aspect is degradation, never failure.</summary>
public static class Aspects
{
    /// <summary>Can be started and supervised. Buys: a library entry, launch, session accounting,
    /// exit codes, a log viewer, pre- and post-launch hooks from third parties, and one screen that
    /// answers "why did this not start".</summary>
    public static readonly AspectId Launchable = new("re.vocab/launchable@1");

    /// <summary>Has a desired state that can be compared to the world and converged. Buys: dry-run
    /// with a step list and a size, drift detection, resumable apply, rollback to a stage boundary,
    /// and repair of one diverged target without redoing everything.</summary>
    public static readonly AspectId Reconcilable = new("re.vocab/reconcilable@1");

    /// <summary>Can be captured and restored. Buys: snapshots before something risky, and backup by a
    /// third-party plugin that never heard of this game. The single clearest demonstration of
    /// cross-game payoff.</summary>
    public static readonly AspectId Snapshotable = new("re.vocab/snapshotable@1");

    /// <summary>Can describe its own settings as data. Buys: a settings screen in a GUI and flags in a
    /// CLI, both rendered from one schema, on the day the game ships and without a line of surface
    /// code.</summary>
    public static readonly AspectId Presentable = new("re.vocab/presentable@1");

    /// <summary>Can list what is inside it, a page at a time. Buys: one "what is in here" view for
    /// any subject, including one holding hundreds of thousands of items.</summary>
    public static readonly AspectId Enumerable = new("re.vocab/enumerable@1");
}

/// <summary>What an ecosystem says about one of its own kinds of subject. The platform stores the
/// claim and routes on it; it never learns what the kind means.</summary>
/// <param name="Kind">The ecosystem's own name for this kind of subject, e.g.
/// <c>eco:acme/profile</c>. Opaque to the platform.</param>
/// <param name="Aspects">The verbs this kind answers. A verb claimed here MUST have a contribution
/// behind it, which is checked at resolve rather than discovered at use.</param>
/// <param name="DisplayName">What a human should see. A localization key or a literal.</param>
public sealed record SubjectKindDeclaration(
    string Kind,
    IReadOnlyList<AspectId> Aspects,
    string DisplayName);

/// <summary>Where ecosystems declare their kinds and where third parties bind to verbs. Static
/// declarations only — no implementation (§12.3).</summary>
public static class VocabularyPoints
{
    /// <summary>Every subject kind the platform knows about, one contribution per kind. The platform
    /// reads only the aspect list; the kind itself stays opaque.</summary>
    public static readonly ExtensionPointId SubjectKinds = new("re.vocab/subject-kinds");

    /// <summary>Implementations of a verb, contributed per subject kind. A third-party plugin binds
    /// HERE — to a verb — and thereby serves every ecosystem that claims it, including ones published
    /// later. This is the point that makes cross-game payoff mechanical rather than aspirational.</summary>
    public static readonly ExtensionPointId AspectProviders = new("re.vocab/aspect-providers");
}
