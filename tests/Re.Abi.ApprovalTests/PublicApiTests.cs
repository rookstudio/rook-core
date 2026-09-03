using System.Reflection;
using FluentAssertions;
using PublicApiGenerator;
using Re.ApiLocks;

namespace Re.Abi.ApprovalTests;

/// <summary>Locks the public API of Re.Abi against accidental drift. Any change to the public
/// surface fails a test and requires a deliberate update to its approved file (modeled on
/// Serilog's ApiApprovalTests and ReLib's approval suite).</summary>
public class PublicApiTests
{
    private const string RegenerateEnvVar = "UPDATE_API_APPROVALS";
    private const string ApprovedFileName = "Re.Abi.txt";
    private const string AllowlistFileName = "domain-allowlist.txt";

    // Budget: <=45 top-level public types (design doc §4).
    private const int TypeBudget = 45;

    [Fact]
    public void AssemblyPublicApiIsStable()
    {
        var assembly = Assembly.Load(new AssemblyName("Re.Abi"));
        var api = assembly.GeneratePublicApi();

        if (Environment.GetEnvironmentVariable(RegenerateEnvVar) == "1")
        {
            var projectDir = FindProjectDir();
            Directory.CreateDirectory(Path.Combine(projectDir, "ApprovedApi"));
            File.WriteAllText(Path.Combine(projectDir, "ApprovedApi", ApprovedFileName), api);
            return;
        }

        var approvedPath = Path.Combine(AppContext.BaseDirectory, "ApprovedApi", ApprovedFileName);
        if (!File.Exists(approvedPath))
        {
            var receivedPath = Path.Combine(AppContext.BaseDirectory, "ApprovedApi",
                $"{Path.GetFileNameWithoutExtension(ApprovedFileName)}.received.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(receivedPath)!);
            File.WriteAllText(receivedPath, api);
            Assert.Fail(
                $"No approved API file '{ApprovedFileName}'. Generated '{Path.GetFullPath(receivedPath)}'. " +
                $"Review it, commit it as ApprovedApi/{ApprovedFileName}, or rerun with {RegenerateEnvVar}=1.");
        }

        var approved = File.ReadAllText(approvedPath);
        Assert.Equal(approved, api);
    }

    [Fact]
    public void PublicTypeBudgetIsRespected()
    {
        var exported = Assembly.Load(new AssemblyName("Re.Abi")).GetExportedTypes();

        FitsBudget(exported).Should().BeTrue(
            $"{exported.Length} public types (top-level and nested); budget is {TypeBudget}. " +
            "Reduce types before widening the limit.");
    }

    [Fact]
    public void PublicApiIsDomainAgnostic()
    {
        var assembly = Assembly.Load(new AssemblyName("Re.Abi"));
        var violations = FindDomainViolations(ApiLock.CollectIdentifiers(assembly), ReadAllowlist());

        violations.Should().BeEmpty(
            $"Re.Abi public API contains domain word(s): {string.Join(", ", violations)}. " +
            "The core must stay game-agnostic; move such concepts to a contract package.");
    }

    // ---- Negative tests: each lock must be provably able to turn red. ----

    [Fact]
    public void DomainProbe_IsCaught()
    {
        // These are exactly the words the lock must reject; if any slips through the check is broken.
        string[][] probes =
        {
            new[] { "IInstances" },                        // instance
            new[] { "IHost.LaunchAsync" },                 // launch (member name, not a parameter)
            new[] { "ModRef" },                            // mod
            new[] { "GameKind", "Minecraft", "Terraria" }, // game, minecraft, terraria
        };

        foreach (var probe in probes)
            FindDomainViolations(probe, Array.Empty<string>())
                .Should().NotBeEmpty($"probe '{string.Join(", ", probe)}' must trip the domain lock");
    }

    [Fact]
    public void DomainProbe_WireModeAndReLauncher_AreNotCaught()
    {
        // Reverse-direction probe: 'WireMode' splits to [Wire, Mode] — the whole word 'Mode' is not
        // the token 'mod' — and 'ReLauncher' is a product name that is neither 'launch' nor 'loader'.
        FindDomainViolations(new[] { "WireMode", "ReLauncher" }, Array.Empty<string>())
            .Should().BeEmpty("wire-transport mode and product name are not domain leaks");
    }

    [Fact]
    public void BudgetProbe_FortySixTypes_IsRejected() =>
        FitsBudget(Enumerable.Repeat(typeof(object), 46)).Should().BeFalse(
            "the probe runs the same count-and-compare pipeline as the real check, so a broken " +
            "filter or an empty type list turns it red");

    [Fact]
    public void DeadAllowlistEntry_IsRejected()
    {
        Action check = () => FindDomainViolations(
            new[] { "IFoo" }, new[] { "Anything.ThatIsNotThere" });
        check.Should().Throw<InvalidOperationException>();
    }

    // ---- Thin wrappers over the shared lock, so the locks above and the negative tests
    // exercise the same logic as every other contract package. ----

    internal static bool FitsBudget(IEnumerable<Type> publicTypes) =>
        ApiLock.FitsBudget(publicTypes, TypeBudget);

    internal static IReadOnlyList<string> FindDomainViolations(
        IEnumerable<string> identifiers, IReadOnlyList<string> allowlistTokens) =>
        ApiLock.FindDomainViolations(identifiers, allowlistTokens);

    private static IReadOnlyList<string> ReadAllowlist() => ApiLock.ReadAllowlist(AllowlistFileName);

    private static string FindProjectDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Re.Abi.ApprovalTests.csproj")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate Re.Abi.ApprovalTests project directory.");
    }
}