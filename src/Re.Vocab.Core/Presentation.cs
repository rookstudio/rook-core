namespace Re.Vocab.Core;

/// <summary>A command result that describes a richer presentation than a flat field list: an
/// ordered set of sections — detail blocks, tables and card galleries — each value carrying the
/// meaning a surface should colour by, and each card an optional image a surface may draw or ignore.
/// <para>Like <see cref="IPresentableResult"/> it describes and never draws (ADR 0004), so the same
/// result feeds a terminal, a GUI or a machine-readable envelope. A result may implement both: a
/// rich-capable surface prefers <see cref="Present"/>, a plain one falls back to
/// <see cref="IPresentableResult.Describe"/>. The vocabulary names structure and meaning only — never
/// a colour, a widget or an ecosystem's concepts — so it stays surface- and ecosystem-neutral.</para></summary>
public interface IRichlyPresentable
{
    /// <summary>The view to present, in display order.</summary>
    PresentationView Present();
}

/// <summary>A whole presentation: sections shown top to bottom.</summary>
/// <param name="Sections">The sections in display order.</param>
public sealed record PresentationView(IReadOnlyList<PresentationSection> Sections)
{
    /// <summary>A view of a single detail block.</summary>
    public static PresentationView Detail(string? title, IReadOnlyList<PresentedField> fields) =>
        new([new FieldsSection(fields) { Title = title }]);
}

/// <summary>One section of a view. A concrete section is a <see cref="FieldsSection"/>,
/// <see cref="TableSection"/> or <see cref="CardsSection"/>; the abstract base carries only the
/// optional heading every section shares.</summary>
public abstract record PresentationSection
{
    /// <summary>An optional heading for the section, or null for an untitled block.</summary>
    public string? Title { get; init; }
}

/// <summary>A key/value detail block: labelled values in display order.</summary>
/// <param name="Fields">The fields to show.</param>
public sealed record FieldsSection(IReadOnlyList<PresentedField> Fields) : PresentationSection;

/// <summary>A table with a header row and body rows. Each row has one value per column, in
/// column order; a short row is padded with "not set" values by the surface. A value may carry an
/// image instead of text, so a column can be a picture column a drawing surface fills.</summary>
/// <param name="Columns">Column headings, left to right.</param>
/// <param name="Rows">Body rows, each a list of values aligned to <paramref name="Columns"/>.</param>
public sealed record TableSection(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<PresentedValue>> Rows) : PresentationSection;

/// <summary>A gallery of cards, each a small titled detail with an optional image.</summary>
/// <param name="Cards">The cards, in display order.</param>
public sealed record CardsSection(IReadOnlyList<PresentedCard> Cards) : PresentationSection;

/// <summary>One card: a heading, an optional image drawn beside or above the detail, and its own
/// fields.</summary>
/// <param name="Title">The card's heading.</param>
/// <param name="Image">An image to draw with the card, or null for a text-only card.</param>
/// <param name="Fields">The card's labelled values, in display order.</param>
public sealed record PresentedCard(
    string Title,
    ImageRef? Image,
    IReadOnlyList<PresentedField> Fields)
{
    /// <summary>The meaning the card's title carries, so a surface can colour a selected or a
    /// failed card by that meaning rather than by re-reading its text.</summary>
    public Emphasis TitleEmphasis { get; init; } = Emphasis.Neutral;
}

/// <summary>One labelled value carrying a semantic emphasis.</summary>
/// <param name="Label">A localization key or literal for a human.</param>
/// <param name="Value">The value and the meaning it carries.</param>
public sealed record PresentedField(string Label, PresentedValue Value)
{
    /// <summary>A neutral field whose value carries no particular meaning.</summary>
    public static PresentedField Of(string label, string? value) =>
        new(label, new PresentedValue(value));

    /// <summary>A field whose value carries a meaning a surface should colour by.</summary>
    public static PresentedField Of(string label, string? value, Emphasis emphasis) =>
        new(label, new PresentedValue(value, emphasis));
}

/// <summary>A value plus the meaning a surface colours by; the text is null for "not set".</summary>
/// <param name="Text">The value as text, or null when there is none.</param>
/// <param name="Emphasis">The meaning the value carries.</param>
public readonly record struct PresentedValue(string? Text, Emphasis Emphasis = Emphasis.Neutral)
{
    /// <summary>An image this value depicts instead of its text — a drawing surface renders it (a
    /// skin head in a table's picture column); a surface that cannot draw falls back to
    /// <see cref="Text"/>. Null for an ordinary textual value.</summary>
    public ImageRef? Image { get; init; }
}

/// <summary>The meaning a value or a card title carries, so a surface chooses colour once by
/// meaning rather than re-sniffing it from text at each surface. Neutral of any palette: a surface
/// maps these to its own colours.</summary>
public enum Emphasis
{
    /// <summary>Ordinary text; the surface's default foreground.</summary>
    Neutral,

    /// <summary>Something present, enabled, healthy or selected.</summary>
    Positive,

    /// <summary>A recommendation or a headline worth the eye.</summary>
    Accent,

    /// <summary>A neutral informational note.</summary>
    Info,

    /// <summary>A caveat, a snapshot, a pre-release — proceed knowingly.</summary>
    Warning,

    /// <summary>A failure or a negative state.</summary>
    Negative,

    /// <summary>Low-priority text: ids, timestamps, secondary detail.</summary>
    Muted,
}

/// <summary>A pixel rectangle inside a raster image, in image coordinates. It is how a producer
/// says "this part is the face" without the surface knowing the image format: a surface samples the
/// region, a surface that ignores crops draws the whole image.</summary>
/// <param name="X">Left edge in pixels.</param>
/// <param name="Y">Top edge in pixels.</param>
/// <param name="Width">Region width in pixels; must be positive.</param>
/// <param name="Height">Region height in pixels; must be positive.</param>
public sealed record ImageCrop(int X, int Y, int Width, int Height);

/// <summary>A reference to an image a surface may render inline (a terminal as coloured cells, a GUI
/// as a bitmap) or ignore entirely. The bytes are addressed by <paramref name="Source"/>, never
/// embedded, so the vocabulary carries no image codec and a surface that cannot draw simply skips
/// it.</summary>
/// <param name="Role">What the image depicts, so a surface picks a fitting renderer without parsing
/// the source.</param>
/// <param name="Source">Where the image bytes are — a local file path in this launcher; empty when
/// only a <see cref="FallbackSeed"/> is available.</param>
public sealed record ImageRef(ImageRole Role, string Source)
{
    /// <summary>A short deterministic seed a surface may use to synthesize a placeholder when the
    /// source is absent or unreadable — a procedural avatar or icon derived from an id, so a card
    /// is never blank.</summary>
    public string? FallbackSeed { get; init; }

    /// <summary>An optional short label a surface may show as the image's own caption — a drawing
    /// surface that frames may give the image its own titled sub-panel beside the detail, while a
    /// surface that ignores images ignores this too. Null for an uncaptioned image.</summary>
    public string? Caption { get; init; }

    /// <summary>The region a producer wants the surface to show, or null for the whole image. A
    /// game that knows its avatar atlas (a face at a fixed offset in a skin) supplies it here; the
    /// surface stays format-neutral and only samples pixels.</summary>
    public ImageCrop? Crop { get; init; }
}

/// <summary>What an image depicts. Neutral of any ecosystem: a surface maps a role to a concrete
/// renderer (an avatar may use the producer's <see cref="ImageRef.Crop"/>, an icon drawn whole) as
/// its own policy.</summary>
public enum ImageRole
{
    /// <summary>A portrait of a person or account — a surface may crop to the producer's face
    /// region or centre-crop when none is given.</summary>
    Avatar,

    /// <summary>A square icon standing for a thing (an instance, a pack).</summary>
    Icon,

    /// <summary>A small emblem or logo (a loader, a provider).</summary>
    Emblem,

    /// <summary>An image with no particular treatment.</summary>
    Generic,
}
