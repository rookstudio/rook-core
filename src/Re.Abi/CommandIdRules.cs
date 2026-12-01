namespace Re.Abi;

/// <summary>Validation rules for command identifiers: dot-separated lower-case segments with at
/// most one <c>/</c> separating a namespace from the local command path.</summary>
/// <remarks>
/// The segment rules mirror <c>Respect.CommandLine.CommandId</c> — a segment starts with a
/// lower-case ASCII letter or digit and continues with lower-case letters, digits or hyphens —
/// extended with the single <c>/</c> the ABI uses to keep a namespace that does not translate to
/// a leading path word (<c>re.product/rimworld.status</c>). Composing a valid id by replacing the
/// separator with a dot therefore always yields a valid Respect id.
/// </remarks>
public static class CommandIdRules
{
    /// <summary>Validates <paramref name="value"/>.</summary>
    /// <param name="value">The candidate command id.</param>
    /// <param name="error">Why the id is invalid, or <see langword="null"/> when it is valid.</param>
    /// <returns><see langword="true"/> when the id is valid.</returns>
    public static bool TryValidate(string? value, out string? error)
    {
        if (string.IsNullOrEmpty(value))
        {
            error = "A command id must not be empty.";
            return false;
        }

        var slash = value.IndexOf('/');
        if (slash >= 0 && value.IndexOf('/', slash + 1) >= 0)
        {
            error = $"Command id '{value}' contains more than one '/'; at most one namespace separator is allowed.";
            return false;
        }

        if (slash >= 0)
        {
            if (!ValidatePart(value[..slash], value, "namespace", out error))
                return false;
            if (!ValidatePart(value[(slash + 1)..], value, "local", out error))
                return false;
        }
        else if (!ValidatePart(value, value, "local", out error))
        {
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>Whether <paramref name="value"/> is a valid command id.</summary>
    /// <param name="value">The candidate command id.</param>
    /// <returns><see langword="true"/> when the id is valid.</returns>
    public static bool IsValid(string? value) => TryValidate(value, out _);

    private static bool ValidatePart(string part, string value, string role, out string? error)
    {
        if (part.Length == 0)
        {
            error = role == "namespace"
                ? $"Command id '{value}' has an empty namespace part before '/'."
                : $"Command id '{value}' has an empty local part after '/'.";
            return false;
        }

        var segmentStart = true;
        foreach (var c in part)
        {
            if (c == '.')
            {
                if (segmentStart)
                {
                    error = $"Command id '{value}' has an empty segment.";
                    return false;
                }

                segmentStart = true;
                continue;
            }

            var valid = segmentStart
                ? char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c)
                : char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-';

            if (!valid)
            {
                error = segmentStart
                    ? $"Command id '{value}' has a segment starting with '{c}'; segments must start with a lower-case ASCII letter or digit."
                    : $"Command id '{value}' contains '{c}'; only lower-case ASCII letters, digits, hyphens, and dots are allowed.";
                return false;
            }

            segmentStart = false;
        }

        if (segmentStart)
        {
            error = $"Command id '{value}' must not end with '.'.";
            return false;
        }

        error = null;
        return true;
    }
}
