namespace Re.Abi;

/// <summary>Trust tiers.</summary>
public enum TrustLevel
{
    /// <summary>Not signed.</summary>
    Unsigned,

    /// <summary>Validly signed.</summary>
    Signed,

    /// <summary>Pinned first-party key.</summary>
    Trusted
}

/// <summary>Outcome of a contribution during resolve.</summary>
public enum ContributionVerdict
{
    /// <summary>Accepted into the extension point.</summary>
    Honored,

    /// <summary>Targeting an extension point nothing declared.</summary>
    UnknownToHost,

    /// <summary>Rejected because the source's trust is below the point's minimum.</summary>
    DeniedByTrust,

    /// <summary>Rejected due to a configuration error (e.g. type mismatch).</summary>
    Misconfigured,

    /// <summary>Competing for a single slot; rejected by conflict policy.</summary>
    Conflicted,

    /// <summary>Superseded by a higher-priority winner on a single slot.</summary>
    Superseded
}

/// <summary>Diagnostic verdict for one contribution of one plugin; basis for <c>rl plugin list</c>
/// and <c>rl doctor</c>.</summary>
public sealed record ContributionStatus(
    ExtensionPointId Point, PluginId Source, ContributionVerdict Verdict, string? Reason)
{
    /// <summary>The module manifest id, when the broker received a loader origin.</summary>
    public string? ModuleId { get; init; }

    /// <summary>The module manifest version, when the broker received a loader origin.</summary>
    public string? ModuleVersion { get; init; }

    /// <summary>Broker-assigned identity for this verdict, stable only for one recorded status.</summary>
    public string? ContributionId { get; init; }

    /// <summary>A stable machine-readable reason token; <see cref="Reason"/> remains the prose
    /// detail and may carry source-specific text.</summary>
    public string? ReasonCode { get; init; }
}