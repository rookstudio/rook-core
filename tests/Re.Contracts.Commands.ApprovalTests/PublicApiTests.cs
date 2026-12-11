using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Re.Abi;
using Re.ApiLocks;

namespace Re.Contracts.Commands.ApprovalTests;

/// <summary>Locks the Re.Contracts.Commands public API against drift, and checks that every declaration type round-trips through System.Text.Json.</summary>
public class PublicApiTests
{
    private const string ApprovedFileName = "Re.Contracts.Commands.txt";

    [Fact]
    public void AssemblyPublicApiIsStable() =>
        ApiLock.AssertApproved(Assembly.Load(new AssemblyName("Re.Contracts.Commands")), ApprovedFileName);

    [Fact]
    public void DeclarationRoundTripsThroughJson()
    {
        var declaration = new CommandDeclaration(
            new CommandId("re.cli/game.select"),
            "Select the game context (persistent)",
            Stability.Stable,
            new[]
            {
                new ParamDeclaration(
                    "game-id", ParamKind.Argument, WireType.String, Required: true,
                    Position: 0, LongName: null, ShortName: null, Help: "the game id",
                    CompleterTypeName: null, Dependencies: null, IdTypeName: null),
                new ParamDeclaration(
                    "flavor", ParamKind.Option, WireType.Enum, Required: false,
                    Position: null, LongName: "--flavor", ShortName: "-f", Help: "flavor",
                    CompleterTypeName: "Acme.Sources.FlavorSource", Dependencies: new[] { "game-id" },
                    IdTypeName: null),
            });

        var json = JsonSerializer.Serialize(declaration);

        var roundTrip = JsonSerializer.Deserialize<CommandDeclaration>(json);
        roundTrip.Should().BeEquivalentTo(declaration);
    }
}