using FluentAssertions;

namespace Re.Abi.ApprovalTests;

/// <summary>Locks the command-id rules the ABI accepts before a surface ever routes it.</summary>
public sealed class CommandIdRulesTests
{
    [Theory]
    [InlineData("re.product/rimworld.status")]
    [InlineData("re.product/rimworld")]
    [InlineData("re.cli/game.select")]
    [InlineData("re.product")]
    [InlineData("a")]
    [InlineData("1/b2")]
    [InlineData("a.b-c/d-e.f")]
    [InlineData("0.1")]
    public void AcceptsWellFormedIds(string id)
    {
        CommandIdRules.TryValidate(id, out var error).Should().BeTrue();
        error.Should().BeNull();
        CommandIdRules.IsValid(id).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("re.product/Bad")]
    [InlineData("re.product/")]
    [InlineData("/re.product")]
    [InlineData("a//b")]
    [InlineData("a/")]
    [InlineData("a..b")]
    [InlineData("a.")]
    [InlineData(".a")]
    [InlineData("a/b/c")]
    [InlineData("a b")]
    [InlineData("a_b")]
    [InlineData("a/-b")]
    [InlineData("a/B")]
    public void RejectsMalformedIds(string? id)
    {
        CommandIdRules.TryValidate(id, out var error).Should().BeFalse();
        error.Should().NotBeNullOrWhiteSpace();
        CommandIdRules.IsValid(id).Should().BeFalse();
    }
}
