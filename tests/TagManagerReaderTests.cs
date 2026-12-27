using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class TagManagerReaderTests
{
    [Fact]
    public void ReadExtractsLayerNames()
    {
        string tagManager = @"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!78 &1
TagManager:
  serializedVersion: 2
  tags: []
  layers:
  - Default
  - TransparentFX
  - Ignore Raycast
  - 
  - Water
  - UI
  - 
  - 
  - PostProcessing
";

        var layers = TagManagerReader.Read(tagManager);

        Assert.Equal(9, layers.Count);
        Assert.Equal("Default", layers[0]);
        Assert.Equal("TransparentFX", layers[1]);
        Assert.Equal("Ignore Raycast", layers[2]);
        Assert.Equal("", layers[3]);
        Assert.Equal("Water", layers[4]);
        Assert.Equal("UI", layers[5]);
        Assert.Equal("", layers[6]);
        Assert.Equal("", layers[7]);
        Assert.Equal("PostProcessing", layers[8]);
    }

    [Fact]
    public void ReadFromProjectSettingsFolderExtractsLayerNames()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var projectSettings = Path.Combine(tempDir, "ProjectSettings");
        Directory.CreateDirectory(projectSettings);
        try
        {
            string assetPath = Path.Combine(tempDir, "ProjectSettings/TagManager.asset");
            File.WriteAllText(assetPath, "%YAML 1.1\n--- !u!78 &1\nTagManager:\n  layers:\n  - Default\n  - Water\n");

            var layers = TagManagerReader.Read(File.ReadAllText(Path.Combine(tempDir, "ProjectSettings/TagManager.asset")));

            Assert.Equal(2, layers.Count);
            Assert.Equal("Default", layers[0]);
            Assert.Equal("Water", layers[1]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ReadInvalidYamlThrowsSceneFormatException()
    {
        string invalid = "not yaml";
        Assert.Throws<SceneFormatException>(() => TagManagerReader.Read(invalid));
    }

    [Fact]
    public void ReadNullThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => TagManagerReader.Read(null!));
    }
}
