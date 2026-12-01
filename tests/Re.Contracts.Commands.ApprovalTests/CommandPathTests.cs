using FluentAssertions;

namespace Re.Contracts.Commands.ApprovalTests;

/// <summary>Locks the one id-to-prefix-and-path split every surface routes through.</summary>
public sealed class CommandPathTests
{
    [Theory]
    [InlineData("re.product/rimworld.status", "re.product", new[] { "rimworld", "status" })]
    [InlineData("re.cli/game.select", "re.cli", new[] { "game", "select" })]
    [InlineData("re.product.rimworld", "re", new[] { "product", "rimworld" })]
    [InlineData("a/b", "a", new[] { "b" })]
    [InlineData("a/b.c", "a", new[] { "b", "c" })]
    [InlineData("ping", "", new[] { "ping" })]
    public void SplitsNamespaceAndPath(string id, string expectedPrefix, string[] expectedSegments)
    {
        CommandPath.TryParse(id, out var prefix, out var segments, out var error).Should().BeTrue();

        error.Should().BeNull();
        prefix.Should().Be(expectedPrefix);
        segments.Should().Equal(expectedSegments);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("re.product/")]
    [InlineData("re.product/Bad")]
    [InlineData("a//b")]
    [InlineData("a..b")]
    public void InvalidIdsFailToParse(string? id)
    {
        CommandPath.TryParse(id, out var prefix, out var segments, out var error).Should().BeFalse();

        error.Should().NotBeNullOrWhiteSpace();
        prefix.Should().BeEmpty();
        segments.Should().BeEmpty();
    }
}
