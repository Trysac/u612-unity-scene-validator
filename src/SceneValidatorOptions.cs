namespace Trysac.UnitySceneValidator;

/// <summary>Options for scene validation.</summary>
public sealed class SceneValidatorOptions
{
    /// <summary>Layer index to name mapping, typically obtained from <see cref="TagManagerReader.Read"/>.</summary>
    public IReadOnlyDictionary<int, string>? LayerNames { get; set; }

    /// <summary>Set of known script GUIDs (from .cs.meta files). Missing scripts with GUIDs not in this set produce USV002.</summary>
    public IReadOnlySet<string>? KnownScriptGuids { get; set; }

    /// <summary>Custom rules to apply in addition to the built-in ones.</summary>
    public IReadOnlyList<ISceneRule>? CustomRules { get; set; }
}
