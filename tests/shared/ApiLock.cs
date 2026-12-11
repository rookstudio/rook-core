using System.Reflection;
using PublicApiGenerator;
using Xunit;

namespace Re.ApiLocks;

/// <summary>Shared mechanics for the public-API locks, so every contract package is held to the same rule; linked into each approval test project by source include, not a shipped package.</summary>
internal static class ApiLock
{
    internal static void AssertApproved(Assembly assembly, string approvedFileName)
    {
        const string regenerateEnvVar = "UPDATE_API_APPROVALS";
        var api = NormalizeLineEndings(assembly.GeneratePublicApi());

        if (Environment.GetEnvironmentVariable(regenerateEnvVar) == "1")
        {
            var projectFile = $"{typeof(ApiLock).Assembly.GetName().Name}.csproj";
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, projectFile)))
                dir = dir.Parent;
            if (dir is null)
                throw new InvalidOperationException($"Could not locate {projectFile}.");

            var approvedDir = Path.Combine(dir.FullName, "ApprovedApi");
            Directory.CreateDirectory(approvedDir);
            File.WriteAllText(Path.Combine(approvedDir, approvedFileName), api);
            return;
        }

        var approvedPath = Path.Combine(AppContext.BaseDirectory, "ApprovedApi", approvedFileName);
        if (!File.Exists(approvedPath))
        {
            var receivedPath = Path.Combine(AppContext.BaseDirectory, "ApprovedApi",
                $"{Path.GetFileNameWithoutExtension(approvedFileName)}.received.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(receivedPath)!);
            File.WriteAllText(receivedPath, api);
            Assert.Fail($"No approved API file '{approvedFileName}'. Generated '{receivedPath}'. " +
                $"Review it, commit it as ApprovedApi/{approvedFileName}, or rerun with {regenerateEnvVar}=1.");
        }

        Assert.Equal(NormalizeLineEndings(File.ReadAllText(approvedPath)), api);
    }

    internal static string NormalizeLineEndings(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>The domain words no kernel-layer package may contain (design law 1, §12.1); matched as whole words, case-insensitively, with plurals spelled out.</summary>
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

    /// <summary>Finds identifiers containing a domain word, excluding allowlisted ones; throws on a dead allowlist token so it must be removed.</summary>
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

    /// <summary>Collects every public type (top-level + nested) and its members as qualified identifiers; constructor parameter names are deliberately not matched (design doc §12.1).</summary>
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
                // Accessors are the property's implementation; the property itself is collected below.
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

    /// <summary>Splits a PascalCase/camelCase identifier into words ("WireMode" -> [Wire, Mode]); non-letters act as word separators.</summary>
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

    /// <summary>Reads an allowlist file: one qualified identifier per line, optional trailing '# justification'; a missing file is an empty allowlist.</summary>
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
