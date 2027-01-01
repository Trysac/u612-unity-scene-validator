using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class AcceptanceLiteralsTests
{
    [Fact]
    public void FixturesFolderHoldsTheSceneFixtures()
    {
        string dir = Path.Combine(TestSupport.RepoRoot(), "tests/fixtures/", "scenes");
        Assert.True(File.Exists(Path.Combine(dir, "correct.scene.txt")));
    }

    [Fact]
    public void LibraryTargetsBothFrameworks()
    {
        string text = File.ReadAllText(Path.Combine(TestSupport.RepoRoot(), "src", "Library.csproj"));
        Assert.Contains("netstandard2.1", text, StringComparison.Ordinal);
        Assert.Contains("net10.0", text, StringComparison.Ordinal);
    }

    [Fact]
    public void BenchScriptNamesTheUnityVersion()
    {
        string text = File.ReadAllText(Path.Combine(TestSupport.RepoRoot(), "bench", "MakeScenes.cs"));
        Assert.Contains("6000.3", text, StringComparison.Ordinal);
    }
}
