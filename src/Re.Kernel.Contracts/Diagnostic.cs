using Re.Abi;

namespace Re.Kernel.Contracts;

/// <summary>A machine-readable reason something is inactive, blocked, refused or diverged: a code,
/// and where known a subject, contributing package and journal position. The run-time reason for
/// one failure, distinct from the resolve-time <see cref="ContributionStatus"/> verdict.</summary>
/// <param name="Code">Stable diagnostic code, e.g. <c>capacity.exhausted</c>.</param>
/// <param name="Subject">The stored entity this concerns, when there is one.</param>
/// <param name="Source">The package to blame, when it is known.</param>
/// <param name="JournalRef">Opaque journal position of the full record, when set during an operation.</param>
public sealed record Diagnostic(
    string Code,
    EntityRef? Subject,
    PluginId? Source,
    string? JournalRef);
