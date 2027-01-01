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
}
