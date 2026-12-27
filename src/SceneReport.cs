namespace Trysac.UnitySceneValidator;

/// <summary>Result of validating a scene.</summary>
public sealed class SceneReport
{
    /// <summary>Findings produced by the validation, in file order.</summary>
    public IReadOnlyList<Finding> Findings { get; }

    /// <summary>Number of stripped prefab objects skipped.</summary>
    public int SkippedPrefabObjects { get; }

    internal SceneReport(IReadOnlyList<Finding> findings, int skippedPrefabObjects)
    {
        Findings = findings;
        SkippedPrefabObjects = skippedPrefabObjects;
    }
}
