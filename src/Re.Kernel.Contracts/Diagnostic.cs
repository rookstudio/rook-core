using Re.Abi;

namespace Re.Kernel.Contracts;

/// <summary>A machine-readable reason something is inactive, blocked, refused or diverged. Every
/// failure the platform produces is attributable: to a code, and where known to a subject, a
/// contributing package and a journal position.
///
/// <para><see cref="Code"/> is a string, not an enum: the taxonomy of failure classes grows for the
/// life of the platform, so it is data. Codes are a public contract — stable, greppable, and
/// documented by whoever owns them — but they are not frozen into this type.</para>
///
/// <para>Distinct from <see cref="ContributionStatus"/>, which is the resolve-time verdict on one
/// contribution. This is the run-time reason for one failure, and it can point at a journal
/// entry.</para></summary>
/// <param name="Code">Stable diagnostic code, e.g. <c>capacity.exhausted</c>.</param>
/// <param name="Subject">The stored entity this concerns, when there is one.</param>
/// <param name="Source">The package to blame, when it is known.</param>
/// <param name="JournalRef">Opaque position in the journal where the full record lives, when the
/// failure happened during an operation.</param>
public sealed record Diagnostic(
    string Code,
    EntityRef? Subject,
    PluginId? Source,
    string? JournalRef);
