using System.Reflection;
using FluentAssertions;
using Re.ApiLocks;

namespace Re.Abi.ApprovalTests;

/// <summary>Locks the public API of Re.Abi against accidental drift; any change fails a test until the approved file is deliberately updated.</summary>
public class PublicApiTests
{
    private const string ApprovedFileName = "Re.Abi.txt";
    private const string AllowlistFileName = "domain-allowlist.txt";

    [Fact]
    public void AssemblyPublicApiIsStable() =>
        ApiLock.AssertApproved(Assembly.Load(new AssemblyName("Re.Abi")), ApprovedFileName);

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
        // Words the lock must reject; if one slips through, the check is broken.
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
    public void DomainProbe_WireModeAndProductName_AreNotCaught()
    {
        // Reverse probe: 'Mode' is not the token 'mod', and 'Rook' is a product name, not 'launch'/'loader'.
        FindDomainViolations(new[] { "WireMode", "Rook" }, Array.Empty<string>())
            .Should().BeEmpty("wire-transport mode and product name are not domain leaks");
    }

    [Fact]
    public void DeadAllowlistEntry_IsRejected()
    {
        Action check = () => FindDomainViolations(
            new[] { "IFoo" }, new[] { "Anything.ThatIsNotThere" });
        check.Should().Throw<InvalidOperationException>();
    }

    // ---- Thin wrappers over the shared lock, so these tests run the same logic as every other contract package. ----

    internal static IReadOnlyList<string> FindDomainViolations(
        IEnumerable<string> identifiers, IReadOnlyList<string> allowlistTokens) =>
        ApiLock.FindDomainViolations(identifiers, allowlistTokens);

    private static IReadOnlyList<string> ReadAllowlist() => ApiLock.ReadAllowlist(AllowlistFileName);
}