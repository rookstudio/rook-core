using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using PublicApiGenerator;
using Re.Abi;
using Re.ApiLocks;

namespace Re.Kernel.Contracts.ApprovalTests;

/// <summary>Locks the Re.Kernel.Contracts public API: approval baseline, domain-word grep, and JSON serializability (these types cross a process boundary to a sandboxed executor).</summary>
public class PublicApiTests
{
    private const string RegenerateEnvVar = "UPDATE_API_APPROVALS";
    private const string ApprovedFileName = "Re.Kernel.Contracts.txt";
    private const string AllowlistFileName = "domain-allowlist.txt";
    private const string AssemblyUnderTest = "Re.Kernel.Contracts";

    // An enum in a carrier package is a frozen taxonomy: anything that grows must be data instead
    // (hence Effect.Kind and Diagnostic.Code are strings). Three members is the ceiling.
    private const int EnumMemberCeiling = 3;

    [Fact]
    public void AssemblyPublicApiIsStable()
    {
        var assembly = Assembly.Load(new AssemblyName(AssemblyUnderTest));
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

        File.ReadAllText(approvedPath).Should().Be(api);
    }

    [Fact]
    public void PublicApiIsDomainAgnostic()
    {
        var assembly = Assembly.Load(new AssemblyName(AssemblyUnderTest));
        var violations = ApiLock.FindDomainViolations(
            ApiLock.CollectIdentifiers(assembly), ApiLock.ReadAllowlist(AllowlistFileName));

        violations.Should().BeEmpty(
            $"{AssemblyUnderTest} public API contains domain word(s): {string.Join(", ", violations)}. " +
            "The convergence layer must stay domain-agnostic; such concepts belong in a vocabulary.");
    }

    [Fact]
    public void EnumsStayClosed()
    {
        var oversized = Assembly.Load(new AssemblyName(AssemblyUnderTest)).GetExportedTypes()
            .Where(t => t.IsEnum)
            .Select(t => (Name: t.Name, Count: Enum.GetNames(t).Length))
            .Where(e => e.Count > EnumMemberCeiling)
            .ToArray();

        oversized.Should().BeEmpty(
            "an enum past " + EnumMemberCeiling + " members is a growing taxonomy, and a taxonomy " +
            "belongs in data, not in a frozen carrier: " +
            string.Join(", ", oversized.Select(e => $"{e.Name} ({e.Count})")));
    }

    [Fact]
    public void ProcessSpecSurvivesTheWireWithoutSecretValues()
    {
        var spec = new ProcessSpec(
            "runtime/java",
            new[] { "-cp", "${libraries}:${client}", "main.Class", "{token}" },
            "instance",
            new Dictionary<string, string>
            {
                ["${libraries}"] = "instance/libraries",
                ["${client}"] = "instance/client.jar",
            },
            new Dictionary<string, string> { ["GAME_PATH"] = "${libraries}" },
            new Dictionary<string, SecretRef>
            {
                ["{token}"] = new("secret://plugin/session"),
            },
            WaitForExit: true,
            new Dictionary<string, string> { ["public-token"] = "[token]" },
            ProcessOwnership.Platform);

        var json = JsonSerializer.Serialize(spec);
        var roundTrip = JsonSerializer.Deserialize<ProcessSpec>(json)!;

        roundTrip.Should().BeEquivalentTo(spec);
        using var document = JsonDocument.Parse(json);
        var wire = document.RootElement;
        var secret = wire.GetProperty("Secrets").GetProperty("{token}");
        secret.EnumerateObject().Select(property => property.Name).Should().Equal("Value");
        secret.GetProperty("Value").GetString().Should().Be("secret://plugin/session");
        wire.GetProperty("Arguments")[3].GetString().Should().Be("{token}");
    }

    [Fact]
    public void ManagedProcessSpecDoesNotFormatSecretBearingCollections()
    {
        // These implementations render their contents, unlike List and Dictionary by default.
        var arguments = new PrintableArguments { "argv-secret" };
        var environment = new PrintableDictionary { ["EXAMPLE"] = "env-secret" };
        var censor = new PrintableDictionary { ["censor-secret"] = "[secret]" };
        var spec = new ManagedProcessSpec("runtime", arguments, "workspace", environment) { Censor = censor };

        var diagnostic = spec.ToString();

        diagnostic.Should().Contain(nameof(ManagedProcessSpec)).And.Contain("[redacted]");
        diagnostic.Should().NotContain("argv-secret").And.NotContain("env-secret").And.NotContain("censor-secret");
    }

    private sealed class PrintableArguments : List<string>
    {
        public override string ToString() => string.Join(", ", this);
    }

    private sealed class PrintableDictionary : Dictionary<string, string>
    {
        public override string ToString() => string.Join(", ", this);
    }

    [Theory]
    [InlineData("DB_PASS", true)]
    [InlineData("Cookie", true)]
    [InlineData("SSH_AUTH_SOCK", true)]
    [InlineData("LD_PRELOAD", true)]
    [InlineData("PATH", false)]
    [InlineData("HOME", false)]
    public void OnlyAllowlistedNamesAreInherited(string name, bool blocked) =>
        SensitiveEnvironment.IsSensitive(name).Should().Be(blocked);

    [Fact]
    public void ProcessOutcomeSurvivesTheWire()
    {
        var outcome = new ProcessOutcome(
            Started: true,
            Successful: false,
            ExitCode: 17,
            StandardOutput: "stdout tail",
            StandardError: "stderr tail",
            Error: "process exited with code 17",
            Duration: TimeSpan.FromSeconds(3));

        var roundTrip = JsonSerializer.Deserialize<ProcessOutcome>(
            JsonSerializer.Serialize(outcome));

        roundTrip.Should().Be(outcome);
    }

    [Fact]
    public void StepEnvelopeSurvivesTheWire()
    {
        // A step reaches a sandboxed executor in another process; if it cannot round-trip, that default is a fiction.
        var step = new StepEnvelope(
            new StepId("step-7"),
            new[]
            {
                new Effect("fs", "opaque://area/one", Write: true),
                new Effect("net", "opaque://host/two", Write: false, ExactBytes: 4096),
            },
            Reversibility.Compensable,
            Interruptible: true,
            new Payload("acme/step.fetch@1", new byte[] { 1, 2, 3, 250 }));

        var roundTrip = JsonSerializer.Deserialize<StepEnvelope>(JsonSerializer.Serialize(step))!;

        roundTrip.Id.Should().Be(step.Id);
        roundTrip.Effects.Should().BeEquivalentTo(step.Effects);
        roundTrip.Reversibility.Should().Be(step.Reversibility);
        roundTrip.Interruptible.Should().Be(step.Interruptible);
        roundTrip.Body.SchemaId.Should().Be(step.Body.SchemaId);
        roundTrip.Body.Bytes.ToArray().Should().Equal(step.Body.Bytes.ToArray());
    }

    [Fact]
    public void QuestionSurvivesTheWire()
    {
        var question = new Question(
            new QuestionId("q-1"), new Payload("acme/consent@1", new byte[] { 9 }), Blocking: true);

        var roundTrip = JsonSerializer.Deserialize<Question>(JsonSerializer.Serialize(question))!;

        roundTrip.Id.Should().Be(question.Id);
        roundTrip.Blocking.Should().Be(question.Blocking);
        roundTrip.Body.Bytes.ToArray().Should().Equal(question.Body.Bytes.ToArray());
    }

    [Fact]
    public void DiagnosticSurvivesTheWire()
    {
        var diagnostic = new Diagnostic(
            "capacity.exhausted", new EntityRef("opaque.kind", "id-3"), new PluginId("acme.pkg"),
            "journal://42");

        var roundTrip = JsonSerializer.Deserialize<Diagnostic>(JsonSerializer.Serialize(diagnostic))!;

        roundTrip.Should().Be(diagnostic);
    }

    // ---- Negative tests: each lock must be provably able to turn red. ----

    [Fact]
    public void DomainProbe_IsCaught()
    {
        string[][] probes =
        {
            new[] { "StepEnvelope.LaunchArgs" }, // launch
            new[] { "InstanceRef" },             // instance
            new[] { "Diagnostic.GameCode" },     // game
        };

        foreach (var probe in probes)
            ApiLock.FindDomainViolations(probe, Array.Empty<string>())
                .Should().NotBeEmpty($"probe '{string.Join(", ", probe)}' must trip the domain lock");
    }

    [Fact]
    public void DeadAllowlistEntry_IsRejected()
    {
        Action check = () => ApiLock.FindDomainViolations(
            new[] { "IFoo" }, new[] { "Anything.ThatIsNotThere" });
        check.Should().Throw<InvalidOperationException>();
    }

    private static string FindProjectDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !File.Exists(Path.Combine(dir.FullName, "Re.Kernel.Contracts.ApprovalTests.csproj")))
            dir = dir.Parent;
        return dir!.FullName;
    }
}
