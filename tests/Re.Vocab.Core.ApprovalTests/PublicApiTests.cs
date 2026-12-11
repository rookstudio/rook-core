using System.Reflection;
using PublicApiGenerator;

namespace Re.Vocab.Core.ApprovalTests;

/// <summary>Locks the Re.Vocab.Core public surface against accidental drift: the vocabulary grows by
/// publishing a package (ADR 0005), so every change here is a reviewed commit, not a side effect.
/// The lock is review-only: it carries no numeric budget and deliberately does not apply the
/// domain-word rule, because this package's exported names are the verbs (launch, snapshot) whose
/// neutrality the rule guards elsewhere.</summary>
public class PublicApiTests
{
    private const string RegenerateEnvVar = "UPDATE_API_APPROVALS";
    private const string ApprovedFileName = "Re.Vocab.Core.txt";

    [Fact]
    public void AssemblyPublicApiIsStable()
    {
        var assembly = Assembly.Load(new AssemblyName("Re.Vocab.Core"));
        var api = assembly.GeneratePublicApi().Replace("\r\n", "\n");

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

    private static string FindProjectDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !File.Exists(Path.Combine(dir.FullName, "Re.Vocab.Core.ApprovalTests.csproj")))
            dir = dir.Parent;
        return dir!.FullName;
    }
}
