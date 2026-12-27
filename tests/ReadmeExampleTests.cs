using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

/// <summary>
/// Runs the usage example from README.md (the same code, with the input files created
/// in a temporary directory) so the documented snippet stays compilable and correct.
/// </summary>
public sealed class ReadmeExampleTests
{
    [Fact]
    public void ReadmeUsageExampleCompilesAndRuns()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        string scenePath = Path.Combine(tempDir, "Assets", "Scenes", "Main.unity");
        string tagManagerPath = Path.Combine(tempDir, "ProjectSettings", "TagManager.asset");
        string scriptsDirectory = Path.Combine(tempDir, "Assets", "Scripts");
        Directory.CreateDirectory(Path.GetDirectoryName(scenePath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(tagManagerPath)!);
        Directory.CreateDirectory(scriptsDirectory);
        try
        {
            File.WriteAllText(scenePath, SceneText);
            File.WriteAllText(tagManagerPath, TagManagerText);

            // ---- README usage example ----
            string sceneText = File.ReadAllText(scenePath);

            var options = new SceneValidatorOptions
            {
                LayerNames = TagManagerReader.Read(File.ReadAllText(tagManagerPath)),
                KnownScriptGuids = MetaIndex.FromDirectory(scriptsDirectory).Guids,
                CustomRules = new ISceneRule[] { new NoCameraRule() }
            };

            SceneReport report = SceneValidator.Validate(sceneText, options);

            foreach (var finding in report.Findings)
            {
                Console.WriteLine($"{finding.RuleId}: {finding.GameObjectPath} ({finding.FileId}) - {finding.Message}");
            }

            Console.WriteLine($"Skipped prefab objects: {report.SkippedPrefabObjects}");
            // ---- end of README usage example ----

            var cameraFinding = Assert.Single(report.Findings);
            Assert.Equal("NO-CAMERA", cameraFinding.RuleId);
            Assert.Equal("Main Camera", cameraFinding.GameObjectPath);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private sealed class NoCameraRule : ISceneRule
    {
        public IEnumerable<Finding> Validate(GameObjectInfo gameObject)
        {
            if (gameObject.Components.Any(c => c.ClassName == "Camera"))
            {
                yield return new Finding("NO-CAMERA", gameObject.Path, gameObject.FileId, "Camera found");
            }
        }
    }

    private const string TagManagerText = @"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!78 &1
TagManager:
  serializedVersion: 2
  layers:
  - Default
";

    private const string SceneText = @"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &100000
GameObject:
  m_ObjectHideFlags: 0
  m_Component:
  - component: {fileID: 100001}
  - component: {fileID: 100002}
  m_Layer: 0
  m_Name: Main Camera
--- !u!4 &100001
Transform:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 100000}
  m_Children: []
  m_Father: {fileID: 0}
--- !u!20 &100002
Camera:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 100000}
  m_Enabled: 1
";
}
