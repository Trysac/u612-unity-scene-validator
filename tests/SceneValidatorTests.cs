using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class SceneValidatorTests
{
    private static readonly Dictionary<int, string> LayerNames = new()
    {
        [0] = "Default",
        [1] = "TransparentFX",
        [2] = "Ignore Raycast",
        [5] = "UI",
        [8] = "PostProcessing",
    };

    private static readonly HashSet<string> KnownGuids = new()
    {
        "1234567890abcdef1234567890abcdef",
        "abcdefabcdefabcdefabcdefabcdefab"
    };

    private static readonly long[] NoChildren = Array.Empty<long>();
    private static readonly long[] ComponentIds100001 = new long[] { 100001L };
    private static readonly long[] ComponentIds100001And100002 = new long[] { 100001L, 100002L };
    private static readonly long[] ComponentIds200001And200002 = new long[] { 200001L, 200002L };
    private static readonly long[] ComponentIds100002 = new long[] { 100002L };
    private static readonly long[] ComponentIds100004 = new long[] { 100004L };
    private static readonly long[] ComponentIds100005And100006 = new long[] { 100005L, 100006L };
    private static readonly long[] ComponentIds100007 = new long[] { 100007L };
    private static readonly long[] Children100002 = new long[] { 100002L };
    private static readonly long[] Children100003 = new long[] { 100003L };
    private static readonly long[] Children100005 = new long[] { 100005L };

    [Fact]
    public void ValidateWithValidSceneReturnsNoFindings()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "Root", layer: 0, componentIds: ComponentIds100001),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: NoChildren),
            ComponentDocument(100002, "SomeComponent", gameObjectId: 100000)
        );

        var options = new SceneValidatorOptions
        {
            LayerNames = LayerNames,
            KnownScriptGuids = KnownGuids
        };

        var report = SceneValidator.Validate(scene, options);

        Assert.Empty(report.Findings);
        Assert.Equal(0, report.SkippedPrefabObjects);
    }

    [Fact]
    public void ValidateMissingScriptFileIdZeroReturnsUSV001()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "BrokenObject", layer: 0, componentIds: ComponentIds100001And100002),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: NoChildren),
            MonoBehaviourDocument(100002, gameObjectId: 100000, scriptFileId: 0, scriptGuid: null)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.Single(report.Findings);
        var finding = report.Findings[0];
        Assert.Equal("USV001", finding.RuleId);
        Assert.Equal("BrokenObject", finding.GameObjectPath);
        Assert.Equal(100000L, finding.FileId);
        Assert.Contains("missing script", finding.Message);
    }

    [Fact]
    public void ValidateMissingScriptBareFileIdZeroReturnsUSV001()
    {
        string scene = BuildScene(
            GameObjectDocument(200000, "BareMissing", layer: 0, componentIds: ComponentIds200001And200002),
            TransformDocument(200001, gameObjectId: 200000, fatherId: 0, children: NoChildren),
            BareMissingScriptDocument(200002, gameObjectId: 200000)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        var finding = Assert.Single(report.Findings);
        Assert.Equal("USV001", finding.RuleId);
        Assert.Equal("BareMissing", finding.GameObjectPath);
    }

    [Fact]
    public void ValidateUnknownScriptGuidReturnsUSV002WithGuid()
    {
        string unknownGuid = "deadbeefdeadbeefdeadbeefdeadbeef";
        string scene = BuildScene(
            GameObjectDocument(100000, "UnknownScript", layer: 0, componentIds: ComponentIds100001And100002),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: NoChildren),
            MonoBehaviourDocument(100002, gameObjectId: 100000, scriptFileId: 11500000, scriptGuid: unknownGuid)
        );

        var options = new SceneValidatorOptions();
        options.LayerNames = LayerNames;
        options.KnownScriptGuids = KnownGuids;

        var report = SceneValidator.Validate(scene, options);

        Assert.Single(report.Findings);
        var finding = report.Findings[0];
        Assert.Equal("USV002", finding.RuleId);
        Assert.Contains(unknownGuid, finding.Message);
    }

    [Fact]
    public void ValidateLayerWithoutNameReturnsUSV003WithExactMessage()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "UnnamedLayer", layer: 9, componentIds: ComponentIds100001),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: NoChildren)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.Single(report.Findings);
        var finding = report.Findings[0];
        Assert.Equal("USV003", finding.RuleId);
        Assert.Equal("layer 9 has no name", finding.Message);
    }

    [Fact]
    public void ValidateRigidbodyWithoutColliderReturnsUSV004()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "PhysicsObject", layer: 0, componentIds: ComponentIds100001And100002),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: NoChildren),
            ComponentDocument(100002, "Rigidbody", gameObjectId: 100000)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.Single(report.Findings);
        var finding = report.Findings[0];
        Assert.Equal("USV004", finding.RuleId);
        Assert.Equal("PhysicsObject", finding.GameObjectPath);
        Assert.Contains("Rigidbody without any collider", finding.Message);
    }

    [Fact]
    public void ValidateRigidbodyWithChildColliderNoUSV004()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "Parent", layer: 0, componentIds: ComponentIds100001And100002),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: Children100003),
            ComponentDocument(100002, "Rigidbody", gameObjectId: 100000),
            GameObjectDocument(100004, "Child", layer: 0, componentIds: ComponentIds100005And100006),
            TransformDocument(100003, gameObjectId: 100004, fatherId: 100001, children: NoChildren),
            ComponentDocument(100006, "BoxCollider", gameObjectId: 100004)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.DoesNotContain(report.Findings, f => f.RuleId == "USV004");
    }

    [Fact]
    public void ValidateGameObjectPathJoinsParentNamesWithSlash()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "Level", layer: 0, componentIds: ComponentIds100001),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: Children100002),
            GameObjectDocument(100003, "Enemies", layer: 0, componentIds: ComponentIds100004),
            TransformDocument(100002, gameObjectId: 100003, fatherId: 100001, children: Children100005),
            GameObjectDocument(100006, "Orc", layer: 9, componentIds: ComponentIds100007),
            TransformDocument(100005, gameObjectId: 100006, fatherId: 100002, children: NoChildren)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        // Expect USV003 on Orc due to layer 9
        var finding = Assert.Single(report.Findings);
        Assert.Equal("USV003", finding.RuleId);
        Assert.Equal("Level/Enemies/Orc", finding.GameObjectPath);
    }

    [Fact]
    public void ValidateStrippedPrefabObjectsAreSkippedAndCounted()
    {
        string scene = BuildScene(
            "%YAML 1.1\n--- !u!1001 &100000 stripped\nPrefabInstance:\n  m_ObjectHideFlags: 0\n",
            GameObjectDocument(100001, "NormalObject", layer: 0, componentIds: ComponentIds100002),
            TransformDocument(100002, gameObjectId: 100001, fatherId: 0, children: NoChildren)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.Equal(1, report.SkippedPrefabObjects);
        // NormalObject should not produce findings (layer 0 is named)
        Assert.DoesNotContain(report.Findings, f => f.GameObjectPath == "NormalObject");
    }

    [Fact]
    public void ValidateBinarySceneThrowsSceneFormatExceptionWithExactMessage()
    {
        string binary = "UnityFS\0\0\0\0\0\0\0\0\0\0";
        var ex = Assert.Throws<SceneFormatException>(() => SceneValidator.Validate(binary));
        Assert.Equal("the scene is not in text format; use Force Text", ex.Message);
    }

    [Fact]
    public void ValidateNoYamlHeaderThrowsSceneFormatException()
    {
        string text = "Just some text without YAML header";
        var ex = Assert.Throws<SceneFormatException>(() => SceneValidator.Validate(text));
        Assert.Equal("the scene is not in text format; use Force Text", ex.Message);
    }

    [Fact]
    public void ValidateRectTransformParentProducesFullPath()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "Canvas", layer: 0, componentIds: ComponentIds100001),
            RectTransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: Children100003),
            GameObjectDocument(100004, "Panel", layer: 9, componentIds: ComponentIds100004),
            RectTransformDocument(100003, gameObjectId: 100004, fatherId: 100001, children: NoChildren)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        var finding = Assert.Single(report.Findings);
        Assert.Equal("USV003", finding.RuleId);
        Assert.Equal("Canvas/Panel", finding.GameObjectPath);
    }

    [Fact]
    public void ValidateRectTransformChildColliderNoUSV004()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "Parent", layer: 0, componentIds: ComponentIds100001And100002),
            RectTransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: Children100003),
            ComponentDocument(100002, "Rigidbody", gameObjectId: 100000),
            GameObjectDocument(100004, "Child", layer: 0, componentIds: ComponentIds100005And100006),
            RectTransformDocument(100003, gameObjectId: 100004, fatherId: 100001, children: NoChildren),
            ComponentDocument(100006, "BoxCollider", gameObjectId: 100004)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.DoesNotContain(report.Findings, f => f.RuleId == "USV004");
    }

    [Fact]
    public void ValidateStrippedTransformReferencesDoNotThrow()
    {
        string strippedTransform = "--- !u!4 &100003 stripped\nTransform:\n  m_ObjectHideFlags: 0\n";
        string scene = BuildScene(
            strippedTransform,
            GameObjectDocument(100000, "Parent", layer: 0, componentIds: ComponentIds100001And100002),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: Children100003),
            ComponentDocument(100002, "Rigidbody", gameObjectId: 100000),
            GameObjectDocument(100004, "Inner", layer: 0, componentIds: ComponentIds100005And100006),
            TransformDocument(100005, gameObjectId: 100004, fatherId: 100003, children: NoChildren)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.Equal(1, report.SkippedPrefabObjects);
        Assert.Contains(report.Findings, f => f.RuleId == "USV004" && f.GameObjectPath == "Parent");
        Assert.DoesNotContain(report.Findings, f => f.GameObjectPath == "Inner");
    }

    [Fact]
    public void ValidateTransformFatherCycleTerminates()
    {
        string scene = BuildScene(
            GameObjectDocument(200000, "A", layer: 9, componentIds: ComponentIds100001),
            TransformDocument(200001, gameObjectId: 200000, fatherId: 200003, children: NoChildren),
            GameObjectDocument(200002, "B", layer: 9, componentIds: ComponentIds100001),
            TransformDocument(200003, gameObjectId: 200002, fatherId: 200001, children: NoChildren)
        );

        var report = SceneValidator.Validate(scene, new SceneValidatorOptions { LayerNames = LayerNames });

        Assert.Equal(2, report.Findings.Count);
        Assert.All(report.Findings, f => Assert.Equal("USV003", f.RuleId));
    }

    [Theory]
    [InlineData("%YAML 1.1\ngarbage")]
    [InlineData("%YAML 1.1\n")]
    public void ValidateTextWithoutAnyDocumentThrowsSceneFormatException(string text)
    {
        var ex = Assert.Throws<SceneFormatException>(() => SceneValidator.Validate(text));
        Assert.Equal("the scene is not in text format; use Force Text", ex.Message);
    }

    [Fact]
    public void ValidateCustomRuleIsAppliedAndFindingIncluded()
    {
        string scene = BuildScene(
            GameObjectDocument(100000, "Main Camera", layer: 0, componentIds: ComponentIds100001And100002),
            TransformDocument(100001, gameObjectId: 100000, fatherId: 0, children: NoChildren),
            ComponentDocument(100002, "Camera", gameObjectId: 100000)
        );

        var customRule = new NoCameraRule();
        var options = new SceneValidatorOptions
        {
            LayerNames = LayerNames,
            CustomRules = new List<ISceneRule> { customRule }
        };

        var report = SceneValidator.Validate(scene, options);

        Assert.Contains(report.Findings, f => f.RuleId == "NO-CAMERA" && f.GameObjectPath == "Main Camera");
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

    // Helpers to build YAML documents
    private static string BuildScene(params string[] documents)
    {
        return "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" + string.Join("\n", documents);
    }

    private static string GameObjectDocument(long id, string name, int layer, long[] componentIds)
    {
        var components = string.Join("\n", componentIds.Select(cid => $"  - component: {{fileID: {cid}}}"));
        return $@"--- !u!1 &{id}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{components}
  m_Layer: {layer}
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
";
    }

    private static string TransformDocument(long id, long gameObjectId, long fatherId, long[] children)
    {
        var childrenList = string.Join(",", children.Select(c => $"{{fileID: {c}}}"));
        if (children.Length == 0)
        {
            childrenList = "[]";
        }
        else
        {
            childrenList = "[" + childrenList + "]";
        }

        return $@"--- !u!4 &{id}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {gameObjectId}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: {childrenList}
  m_Father: {{fileID: {fatherId}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
";
    }

    private static string RectTransformDocument(long id, long gameObjectId, long fatherId, long[] children)
    {
        var childrenList = children.Length == 0
            ? "[]"
            : "[" + string.Join(",", children.Select(c => $"{{fileID: {c}}}")) + "]";

        return $@"--- !u!224 &{id}
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {gameObjectId}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_Children: {childrenList}
  m_Father: {{fileID: {fatherId}}}
";
    }

    private static string MonoBehaviourDocument(long id, long gameObjectId, long scriptFileId, string? scriptGuid)
    {
        string scriptRef = $"{{fileID: {scriptFileId}";
        if (scriptGuid != null)
        {
            scriptRef += $", guid: {scriptGuid}";
        }

        scriptRef += ", type: 3}";
        return $@"--- !u!114 &{id}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {gameObjectId}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {scriptRef}
  m_Name: 
  m_EditorClassIdentifier: 
";
    }

    private static string BareMissingScriptDocument(long id, long gameObjectId)
    {
        return "--- !u!114 &" + id + "\n" +
               "MonoBehaviour:\n" +
               "  m_ObjectHideFlags: 0\n" +
               "  m_GameObject: {fileID: " + gameObjectId + "}\n" +
               "  m_Script: {fileID: 0}\n" +
               "  m_Name: \n";
    }

    private static string ComponentDocument(long id, string className, long gameObjectId)
    {
        return $@"--- !u!1 &{id}
{className}:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {gameObjectId}}}
";
    }
}
