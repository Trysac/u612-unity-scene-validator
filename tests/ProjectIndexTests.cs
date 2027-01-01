using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class ProjectIndexTests
{
    [Fact]
    public void BuildCollectsGuidsFromAssetsPackagesAndPackageCache()
    {
        using var p = TestSupport.NewProject("x");
        var index = ProjectIndex.Build(p.Root);

        Assert.Contains(TestSupport.PlayerGuid, index.Guids);
        Assert.Contains("44444444444444444444444444444444", index.Guids);
        Assert.Contains(TestSupport.CacheGuid, index.Guids);
        Assert.Empty(index.MissingFolders);
    }

    [Fact]
    public void BuildListsMissingFolders()
    {
        using var p = TestSupport.NewProject("x", withPackages: false);
        var index = ProjectIndex.Build(p.Root);

        Assert.Equal(new List<string> { "Packages", "Library/PackageCache" }, index.MissingFolders.ToList());
        Assert.DoesNotContain(TestSupport.CacheGuid, index.Guids);
    }

    [Fact]
    public void BuildIgnoresMetaFilesWithoutAValidGuidOrTooLarge()
    {
        using var p = new TestProject();
        p.Write("Assets/a.cs.meta", "fileFormatVersion: 2\nguid: nothex\n");
        p.Write("Assets/b.cs.meta", "fileFormatVersion: 2\n");
        p.Write("Assets/c.cs.meta", "guid: 55555555555555555555555555555555\n" + new string('#', 70000));
        p.Write("Assets/d.cs.meta", "guid: 66666666666666666666666666666666  \n");

        var index = ProjectIndex.Build(p.Root);

        Assert.Single(index.Guids);
        Assert.Contains("66666666666666666666666666666666", index.Guids);
    }

    [Fact]
    public void BuildThrowsWhenTheRootDoesNotExist()
    {
        Assert.Throws<DirectoryNotFoundException>(() => ProjectIndex.Build(Path.Combine(Path.GetTempPath(), "usv-missing-" + Guid.NewGuid().ToString("N"))));
    }

    [Fact]
    public void BuildRejectsEmptyRoot()
    {
        Assert.ThrowsAny<ArgumentException>(() => ProjectIndex.Build(string.Empty));
        Assert.ThrowsAny<ArgumentException>(() => ProjectIndex.Build(null!));
    }
}

public sealed class ProjectLayersTests
{
    [Fact]
    public void ParseReadsNamedLayersByIndex()
    {
        var layers = ProjectLayers.Parse(TestSupport.TagManager());

        Assert.Equal("Default", layers[0]);
        Assert.Equal("Player", layers[8]);
        Assert.False(layers.ContainsKey(9));
        Assert.False(layers.ContainsKey(3));
    }

    [Fact]
    public void ParseWithoutLayersSectionIsEmpty()
    {
        Assert.Empty(ProjectLayers.Parse("tags: []\n"));
    }

    [Fact]
    public void ParseStopsAfter32Layers()
    {
        string text = "layers:\n" + string.Concat(Enumerable.Range(0, 40).Select(i => "  - L" + i + "\n"));

        Assert.Equal(32, ProjectLayers.Parse(text).Count);
    }

    [Fact]
    public void ParseRejectsNull()
    {
        Assert.ThrowsAny<ArgumentException>(() => ProjectLayers.Parse(null!));
    }

    [Fact]
    public void ReadReturnsNullWhenTheFileIsMissing()
    {
        using var p = new TestProject();
        Assert.Null(ProjectLayers.Read(p.Root));
    }

    [Fact]
    public void ReadParsesTheFileAndRejectsHugeOnes()
    {
        using var p = new TestProject();
        p.Write("ProjectSettings/TagManager.asset", TestSupport.TagManager());
        Assert.Equal("UI", ProjectLayers.Read(p.Root)![5]);

        p.Write("ProjectSettings/TagManager.asset", new string('a', 1024 * 1024 + 1));
        Assert.Throws<InvalidDataException>(() => ProjectLayers.Read(p.Root));
    }
}
