using Re.Abi;

namespace Re.Vocab.Core;

/// <summary>A writable opaque storage target declared by the ecosystem that owns the subject kind.</summary>
/// <param name="Kind">The effect family that writes this target, e.g. <c>fs</c>.</param>
/// <param name="Target">Opaque target prefix; no physical path grammar is exposed to the platform.</param>
/// <param name="Custody">Who owns the target. A foreign target cannot be declared writable.</param>
public sealed record WritableRootDeclaration(
    string Kind,
    string Target,
    Custody Custody);

/// <summary>A subtree that remains protected inside an otherwise writable root.</summary>
/// <param name="Kind">The effect family whose writes the protection covers.</param>
/// <param name="Prefix">Opaque target prefix covered by the protection.</param>
/// <param name="Reason">Stable machine-readable reason for the protection, suitable for consent and diagnostics.</param>
/// <param name="Custody">Who owns the protected content.</param>
public sealed record SealedSubtreeDeclaration(
    string Kind,
    string Prefix,
    string Reason,
    Custody Custody);

/// <summary>The storage authority an ecosystem requests for one subject, expressed only as opaque targets.</summary>
/// <param name="WritableRoots">Target prefixes the subject's operations may request permission to write.</param>
/// <param name="SealedSubtrees">Protected subtrees that require the platform's separate seal policy.</param>
public sealed record StorageBoundaryDeclaration(
    IReadOnlyList<WritableRootDeclaration> WritableRoots,
    IReadOnlyList<SealedSubtreeDeclaration> SealedSubtrees);

/// <summary>Describes ecosystem-owned storage boundaries without teaching the platform what a subject means.</summary>
public interface IStorageBoundaryProvider
{
    /// <summary>Returns the writable roots and protected subtrees for <paramref name="subject"/> without performing effects.</summary>
    /// <param name="subject">The opaque subject whose storage boundaries are requested.</param>
    /// <param name="ct">Cancellation.</param>
    Task<StorageBoundaryDeclaration> DescribeAsync(
        EntityRef subject,
        CancellationToken ct);
}
