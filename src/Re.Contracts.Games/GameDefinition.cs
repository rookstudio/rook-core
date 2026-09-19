namespace Re.Contracts.Games;

/// <summary>Identifies a game definition, e.g. <c>minecraft</c>; convention: lowercase, dots and
/// hyphens only. Lives here rather than the ABI, which stays game-agnostic (§12.1).</summary>
public readonly record struct GameId(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>Contribution to the <c>re.games/definitions</c> extension point: a game the platform
/// can launch instances of; v0.2 carries identity only.</summary>
public sealed record GameDefinition(GameId Id, string DisplayName);