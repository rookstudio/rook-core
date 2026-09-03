using System.Reflection;

namespace Re.ApiLocks;

/// <summary>Shared mechanics for the public-API locks, so the budget check and the domain-word grep
/// live in ONE place and every contract package is held to the same rule. Linked into each approval
/// test project by source include — a lock is test infrastructure, not a shipped package.</summary>
internal static class ApiLock
{
    /// <summary>The domain words no kernel-layer package may contain (design law 1, §12.1).
    /// Identifiers are split into words and matched as WHOLE words, case-insensitively, with plurals
    /// spelled out — so Instances, LaunchPlan, ModRef and GameKind are caught, while WireMode
    /// ('Mode' is not the token 'mod') and ReLauncher (a product name) are not.</summary>
    internal static readonly string[] DomainWords =
    {
        "instance", "instances",
        "mod", "mods",
        "version",
        "game", "games",
        "account", "accounts",
        "loader", "loaders",
        "launch",
        "minecraft",
        "terraria",
    };

    /// <summary>Whether an assembly's public types fit <paramref name="budget"/>. Nested public types
    /// count: a type a plugin can name is public API wherever it is declared, so nesting a carrier
    /// inside another type is not a way around the budget. This is the whole check — the budget tests
    /// and their negative probes call it, so a probe exercises the real pipeline rather than the
    /// comparison `16 &lt;= 15`, which proves nothing about the counting.</summary>
    internal static bool FitsBudget(IEnumerable<Type> publicTypes, int budget) =>
        publicTypes.Count() <= budget;

    /// <summary>Finds identifiers containing a domain word, excluding allowlisted ones. Throws when
    /// an allowlist token matches no real identifier: a dead entry means the API changed or the
    /// entry never was legitimate, and either way it must be removed.</summary>
    /// <param name="identifiers">Qualified identifiers collected from the assembly.</param>
    /// <param name="allowlistTokens">Verbatim identifiers permitted to carry a domain word.</param>
    /// <returns>The violating identifiers, empty when the surface is clean.</returns>
    internal static IReadOnlyList<string> FindDomainViolations(
        IEnumerable<string> identifiers, IReadOnlyList<string> allowlistTokens)
    {
        var identifierList = identifiers.ToList();

        foreach (var token in allowlistTokens)
            if (!identifierList.Contains(token, StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"Dead domain-allowlist token '{token}' matches no public type or member; remove it.");

        var violations = new List<string>();
        foreach (var identifier in identifierList)
        {
            if (allowlistTokens.Contains(identifier, StringComparer.OrdinalIgnoreCase))
                continue;

            if (SplitIntoWords(identifier).Any(w => DomainWords.Contains(w, StringComparer.OrdinalIgnoreCase)))
                violations.Add(identifier);
        }

        return violations;
    }

    /// <summary>Collects every public type (top-level + nested) and its members as qualified
    /// identifiers ("Outer.Nested.Member"): properties, methods, fields, events and generic
    /// parameters. Constructor parameter names are deliberately not matched — a parameter is not a
    /// domain leak (design doc §12.1).</summary>
    /// <param name="assembly">The assembly whose public surface to walk.</param>
    /// <returns>Qualified identifiers, in walk order.</returns>
    internal static IEnumerable<string> CollectIdentifiers(Assembly assembly)
    {
        const BindingFlags memberFlags =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var pending = new Queue<Type>(assembly.GetExportedTypes());
        var seen = new HashSet<Type>();

        while (pending.Count > 0)
        {
            var type = pending.Dequeue();
            if (!seen.Add(type))
                continue;

            var typeName = type.Name;
            for (var declaring = type.DeclaringType; declaring != null; declaring = declaring.DeclaringType)
                typeName = declaring.Name + "." + typeName;
            yield return typeName;

            foreach (var nested in type.GetNestedTypes(BindingFlags.Public))
                pending.Enqueue(nested);

            foreach (var genericParam in type.GetGenericArguments())
                yield return $"{typeName}.{genericParam.Name}";

            foreach (var method in type.GetMethods(memberFlags))
            {
                // Property/event accessors are the property's implementation, not part of the
                // surface; the property itself is collected below.
                if (method.Name.StartsWith("get_", StringComparison.Ordinal)
                    || method.Name.StartsWith("set_", StringComparison.Ordinal)
                    || method.Name.StartsWith("add_", StringComparison.Ordinal)
                    || method.Name.StartsWith("remove_", StringComparison.Ordinal))
                    continue;
                yield return $"{typeName}.{method.Name}";
                foreach (var genericParam in method.GetGenericArguments())
                    yield return $"{typeName}.{method.Name}.{genericParam.Name}";
            }

            foreach (var property in type.GetProperties(memberFlags))
                yield return $"{typeName}.{property.Name}";
            foreach (var field in type.GetFields(memberFlags))
                yield return $"{typeName}.{field.Name}";
            foreach (var @event in type.GetEvents(memberFlags))
                yield return $"{typeName}.{@event.Name}";
        }
    }

    /// <summary>Splits a PascalCase/camelCase identifier into words: "WireMode" -> [Wire, Mode],
    /// "IActivationContext" -> [I, Activation, Context], "schemaVersion" -> [schema, Version].
    /// Non-letters act as word separators.</summary>
    /// <param name="identifier">The identifier to split.</param>
    /// <returns>Its words, in order.</returns>
    internal static IEnumerable<string> SplitIntoWords(string identifier)
    {
        for (var i = 0; i < identifier.Length;)
        {
            if (!char.IsLetter(identifier[i]))
            {
                i++;
                continue;
            }

            var start = i++;
            while (i < identifier.Length)
            {
                var c = identifier[i];
                if (!char.IsLetter(c))
                    break;
                if (char.IsUpper(c) && char.IsLower(identifier[i - 1]))
                    break; // camelCase boundary: ...xY
                if (char.IsUpper(c) && i + 1 < identifier.Length &&
                    char.IsLower(identifier[i + 1]) && i > start)
                    break; // acronym boundary: XYZy -> XY, Zy
                i++;
            }

            yield return identifier.Substring(start, i - start);
        }
    }

    /// <summary>Reads an allowlist file: one qualified identifier per line, optional trailing
    /// '# justification'. Missing file means an empty allowlist, which is the healthy state.</summary>
    /// <param name="fileName">File name inside the test output's <c>ApprovedApi</c> folder.</param>
    /// <returns>The allowlisted tokens.</returns>
    internal static IReadOnlyList<string> ReadAllowlist(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "ApprovedApi", fileName);
        if (!File.Exists(path))
            return Array.Empty<string>();

        return File.ReadAllLines(path)
            .Select(l => l.Split('#')[0].Trim())
            .Where(l => l.Length > 0)
            .ToList();
    }
}
