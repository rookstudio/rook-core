namespace Re.Kernel.Contracts;

/// <summary>One declared external effect: what a step touches, addressed opaquely.</summary>
/// <param name="Kind">Open-ended effect family, e.g. <c>fs</c>, <c>net</c>, <c>proc</c>. A string
/// and not an enum on purpose: the set of effect families grows over the life of the platform, so
/// it is data, not a frozen type. The kernel routes on it; it does not enumerate it.</param>
/// <param name="Target">Opaque address of the touched resource within <paramref name="Kind"/>. The
/// kernel compares targets and their prefixes; it never parses their structure.</param>
/// <param name="Write">Whether the effect mutates <paramref name="Target"/>. The one distinction
/// the kernel is required to read: without it there is no write-set, and without a write-set a plan
/// cannot be validated for conflicts before the first byte is written.</param>
public readonly record struct Effect(string Kind, string Target, bool Write);

/// <summary>An unforgeable, attenuable handle to a bounded set of external effects. Holding one is
/// the only way an effect happens; the enforcement point is the handle's existence, not a check
/// inside a call.
///
/// <para>Forging an implementation gains nothing: the kernel never accepts a capability handed to
/// it, it only hands them out, and a fabricated handle performs no effect because the effect lives
/// in the kernel's implementation behind it.</para>
///
/// <para>Deliberately carries no enumeration of right kinds. Which rights exist is data that grows
/// with the platform; this type only carries the bounded set one handle covers.</para></summary>
public interface ICapability : IDisposable
{
    /// <summary>The effects this handle covers. Authored by the kernel from what the step declared;
    /// surfaced back for diagnostics.</summary>
    IReadOnlyList<Effect> Effects { get; }

    /// <summary>True once the handle stopped granting anything. A revoked handle fails every
    /// subsequent use — this is how a step is cancelled against code that does not cooperate.
    /// Revocation is driven by the kernel; a holder observes it, it does not perform it.</summary>
    bool IsRevoked { get; }

    /// <summary>Derives a narrower handle covering <paramref name="subset"/>. Attenuation only ever
    /// narrows: a handle cannot be widened, and two handles cannot be combined into a broader one.
    /// Throws when <paramref name="subset"/> is not covered by <see cref="Effects"/>.</summary>
    /// <param name="subset">Effects the derived handle should cover; must be within
    /// <see cref="Effects"/>.</param>
    /// <returns>A new handle, revoked independently of this one.</returns>
    ICapability Attenuate(IReadOnlyList<Effect> subset);
}
