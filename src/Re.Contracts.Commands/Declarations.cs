using Re.Abi;

namespace Re.Contracts.Commands;

/// <summary>The externally visible effect a parameter can authorize. A surface uses it to warn
/// before submitting, not as enforcement: the command itself still refuses without its consent
/// flag.</summary>
[Flags]
public enum ParamEffect
{
    /// <summary>No effect outside the command's own durable state.</summary>
    None = 0,

    /// <summary>The parameter allows a network request.</summary>
    Network = 1,

    /// <summary>The parameter allows starting an external process.</summary>
    Process = 2,

    /// <summary>The parameter allows writing or replacing durable content.</summary>
    Write = 4,

    /// <summary>The parameter allows deleting durable content.</summary>
    Delete = 8,
}

/// <summary>How a parameter is bound from the command line.</summary>
public enum ParamKind
{
    /// <summary>A positional argument, bound by position.</summary>
    Argument,

    /// <summary>A named option taking a value (<c>--name value</c>).</summary>
    Option,

    /// <summary>A named boolean switch (<c>--force</c>), no value.</summary>
    Flag,
}

/// <summary>The wire transport shape of a parameter value. Everything a command binds is one of
/// these; a <see cref="Id"/> is a domain id-type wrapped around a single string.</summary>
public enum WireType
{
    /// <summary>A string.</summary>
    String,

    /// <summary>A 32-bit integer.</summary>
    Int32,

    /// <summary>A boolean.</summary>
    Boolean,

    /// <summary>A GUID.</summary>
    Guid,

    /// <summary>An enum value, transported as its member name string.</summary>
    Enum,

    /// <summary>A domain id-type with a single public string constructor (e.g. PluginId).</summary>
    Id,
}

/// <summary>Neutral form control a surface may render for a parameter; presentation only.</summary>
public enum ParamControl
{
    /// <summary>Plain text.</summary>
    Text,
    /// <summary>Integer/number input.</summary>
    Number,
    /// <summary>Existing file path; a surface may offer a picker.</summary>
    File,
    /// <summary>Existing directory path; a surface may offer a picker.</summary>
    Directory,
}

/// <summary>The declarative, immutable, JSON-serializable shape of a single command parameter.</summary>
/// <remarks><c>EnumValues</c> is, for a <see cref="WireType.Enum"/> parameter, the closed set of
/// accepted tokens — the enum's member names as the surface spells them (lowercase) — so a surface
/// can offer them as completions and list them in help without loading the enum type; it is
/// <see langword="null"/> for every other wire type. A bad value is still refused when the input
/// record is built, so this is presentation, not enforcement.</remarks>
public sealed record ParamDeclaration(
    string Name,
    ParamKind Kind,
    WireType WireType,
    bool Required,
    int? Position,
    string? LongName,
    string? ShortName,
    string? Help,
    string? CompleterTypeName,
    string[]? Dependencies,
    string? IdTypeName,
    string[]? EnumValues = null,
    ParamEffect Effect = ParamEffect.None,
    string[]? Requires = null,
    ParamControl Control = ParamControl.Text);

/// <summary>The declarative, immutable, JSON-serializable shape of a command, derived from its
/// <c>TIn</c> record and attributes by the declaration builder.</summary>
public sealed record CommandDeclaration(
    CommandId Id,
    string? Summary,
    Stability Stability,
    IReadOnlyList<ParamDeclaration> Params,
    string? Description = null,
    IReadOnlyList<string>? Examples = null,
    CommandExecution Execution = CommandExecution.Standard,
    string? Preflight = null,
    string? PayloadType = null,
    CommandVisibility Visibility = CommandVisibility.Normal);

/// <summary>A completion autosuggest request the host fills from the declaration, bound sibling
/// values and completer config, then hands to the provider.</summary>
/// <param name="Prefix">The partial value being completed; empty when no value was started.</param>
/// <param name="SiblingValues">Typed text — not bound values — of this parameter's declared
/// dependencies, keyed by wire name; a declared dependency nothing was typed for is present and
/// null, so "declared but not given" stays distinguishable from "never a dependency".</param>
/// <param name="Config">The per-command completer configuration from
/// <c>[Completer(Config = …)]</c>, or <see langword="null"/> when the command gave none.</param>
public sealed record CompletionRequest(
    string Prefix,
    IReadOnlyDictionary<string, object?> SiblingValues,
    object? Config);

/// <summary>One completion candidate: the text that would be inserted, and an optional one-line
/// description a shell that supports it (zsh, fish) shows beside the value. The description is for a
/// person reading a menu, never part of what is inserted, so a provider may put a version, a count,
/// or a status there — whatever makes the right choice obvious at a glance.</summary>
/// <param name="Value">The text inserted when this candidate is chosen.</param>
/// <param name="Description">A short human-facing gloss, or null for a bare value.</param>
public sealed record CompletionCandidate(string Value, string? Description = null);

/// <summary>A completion provider for a single parameter; sibling values arrive as typed text,
/// not bound values.</summary>
public interface ICompletionSource
{
    /// <summary>Returns the candidates matching <paramref name="request"/>, each a value with an
    /// optional description.</summary>
    Task<IReadOnlyList<CompletionCandidate>> CompleteAsync(
        CompletionRequest request, CancellationToken ct);
}