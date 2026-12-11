using System.Collections.Immutable;
using Re.Abi;

namespace Re.Contracts.Commands;

/// <summary>The single id-to-path split every surface uses: an ABI command id becomes the
/// namespace prefix and the words a user types, so routing, synthesis and completion cannot
/// disagree about where a command lives.</summary>
/// <remarks>
/// With a <c>/</c> the prefix is the part before it and the local path the part after; without
/// one the first dotted segment is the namespace and the rest is the path
/// (<c>re.cli/game.select</c> gives <c>game select</c> under <c>re.cli</c>, while
/// <c>re.cli.game.select</c> gives <c>cli game select</c> under <c>re</c>).
/// </remarks>
public static class CommandPath
{
    /// <summary>Splits <paramref name="id"/> at its namespace separator.</summary>
    /// <param name="id">The command id; validated with <see cref="CommandIdRules.TryValidate"/>.</param>
    /// <param name="prefix">The namespace, or the empty string when the id names no namespace.</param>
    /// <param name="segments">The path words after the namespace, in order.</param>
    /// <param name="error">Why the id is invalid, or <see langword="null"/> when it is valid.</param>
    /// <returns><see langword="true"/> when the id is valid and was split.</returns>
    public static bool TryParse(
        string? id, out string prefix, out ImmutableArray<string> segments, out string? error)
    {
        if (!CommandIdRules.TryValidate(id, out error))
        {
            prefix = string.Empty;
            segments = [];
            return false;
        }

        var value = id!;
        var slash = value.IndexOf('/');
        string local;
        if (slash >= 0)
        {
            prefix = value[..slash];
            local = value[(slash + 1)..];
        }
        else
        {
            var dot = value.IndexOf('.');
            prefix = dot >= 0 ? value[..dot] : string.Empty;
            local = dot >= 0 ? value[(dot + 1)..] : value;
        }

        segments = [.. local.Split('.')];
        error = null;
        return true;
    }
}
