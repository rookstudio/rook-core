namespace Re.Kernel.Contracts;

/// <summary>One declared external effect: what a step touches, addressed opaquely.</summary>
/// <param name="Kind">Open-ended effect family, e.g. <c>fs</c> or <c>net</c>; a string, not an enum.</param>
/// <param name="Target">Opaque address within <paramref name="Kind"/>; compared but never parsed.</param>
/// <param name="Write">Whether the effect mutates <paramref name="Target"/>; the one distinction the kernel reads.</param>
/// <param name="ExactBytes">Exact representation size a bounded read must yield; null when the
/// effect carries no byte-count promise.</param>
public readonly record struct Effect(
    string Kind,
    string Target,
    bool Write,
    long? ExactBytes = null);

/// <summary>An unforgeable, attenuable handle to a bounded set of external effects; the kernel only
/// hands handles out, never accepts one, so a fabricated handle performs nothing.</summary>
public interface ICapability : IDisposable
{
    /// <summary>The effects this handle covers, authored by the kernel from the step's declaration.</summary>
    IReadOnlyList<Effect> Effects { get; }

    /// <summary>True once the handle stopped granting anything; a revoked handle fails every
    /// subsequent use, which is how a step is cancelled against uncooperative code.</summary>
    bool IsRevoked { get; }

    /// <summary>Derives a narrower handle covering <paramref name="subset"/>; throws when it is not
    /// covered by <see cref="Effects"/>. Attenuation only ever narrows, and the derived handle is
    /// revoked independently of this one.</summary>
    ICapability Attenuate(IReadOnlyList<Effect> subset);
}
