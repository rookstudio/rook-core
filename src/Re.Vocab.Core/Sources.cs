namespace Re.Vocab.Core;

/// <summary>Where an ecosystem needs to reach outside the machine, declared before it plans
/// anything. An ecosystem that fetches content cannot be granted its targets alone: the bytes come
/// from somewhere, and "somewhere" is the part a person actually cares about. So the reach is
/// declared as data, shown, consented to once, and enforced by prefix — a step naming a source
/// outside the consented set is refused before the first byte, whatever the plan says it is
/// for.</summary>
/// <param name="Kind">The effect family this source belongs to, e.g. <c>net</c>; the same string a
/// step's <c>Effect</c> carries, so a grant and a step meet on one word.</param>
/// <param name="Prefix">Opaque address prefix the ecosystem needs, e.g.
/// <c>https://libraries.minecraft.net/</c>. Compared by prefix on a separator boundary, never
/// parsed: the platform learns no scheme, host or path grammar from it. A trailing separator is what
/// makes a prefix cover a subtree rather than one exact address.</param>
/// <param name="Purpose">Why, in the ecosystem's own words, surfaced verbatim next to the prefix
/// when consent is asked for. A prefix without a reason is a prompt a person cannot answer.</param>
public sealed record SourceDeclaration(string Kind, string Prefix, string Purpose);
