using System.Reflection;
using Re.ApiLocks;

namespace Re.Vocab.Core.ApprovalTests;

/// <summary>Locks the Re.Vocab.Core public surface against accidental drift: the vocabulary grows by
/// publishing a package (ADR 0005), so every change here is a reviewed commit, not a side effect.
/// The lock is review-only: it carries no numeric budget and deliberately does not apply the
/// domain-word rule, because this package's exported names are the verbs (launch, snapshot) whose
/// neutrality the rule guards elsewhere.</summary>
public class PublicApiTests
{
    private const string ApprovedFileName = "Re.Vocab.Core.txt";

    [Fact]
    public void AssemblyPublicApiIsStable() =>
        ApiLock.AssertApproved(Assembly.Load(new AssemblyName("Re.Vocab.Core")), ApprovedFileName);
}
