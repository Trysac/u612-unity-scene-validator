namespace Trysac.UnitySceneValidator;

/// <summary>Validates Unity scene files (text YAML format).</summary>
public static class SceneValidator
{
    /// <summary>Validates the given scene text and returns a report.</summary>
    /// <param name="sceneText">The scene file contents.</param>
    /// <param name="options">Optional validation options.</param>
    /// <returns>A <see cref="SceneReport"/> with findings and skipped prefab count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sceneText"/> is null.</exception>
    /// <exception cref="SceneFormatException">The text is not a Unity text scene.</exception>
    public static SceneReport Validate(string sceneText, SceneValidatorOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(sceneText);
        options ??= new SceneValidatorOptions();

        var parser = new Internal.SceneParser();
        var documents = parser.Parse(sceneText);
        var graph = Internal.SceneGraph.Build(documents, out int skippedPrefabObjects);

        var findings = new List<Finding>();
        foreach (var go in graph.GameObjectsInOrder)
        {
            var path = graph.GetPath(go.Id);
            var components = graph.GetComponentsForGameObject(go.Id)
                .Select(c => new ComponentInfo(c.ClassName, c.Id, c.ScriptFileId, c.ScriptGuid))
                .ToList();

            var info = new GameObjectInfo(go.Name, go.Layer, path, go.Id, components);

            // USV003: unnamed layer
            if (options.LayerNames == null || !options.LayerNames.TryGetValue(go.Layer, out var layerName) || string.IsNullOrEmpty(layerName))
            {
                findings.Add(new Finding("USV003", path, go.Id, $"layer {go.Layer} has no name"));
            }

            // USV001: missing script (fileID 0)
            foreach (var comp in components.Where(c => c.ClassName == "MonoBehaviour" && c.ScriptFileId == 0))
            {
                findings.Add(new Finding("USV001", path, go.Id, "missing script reference"));
            }

            // USV002: unknown script GUID
            if (options.KnownScriptGuids != null)
            {
                foreach (var comp in components.Where(c => c.ClassName == "MonoBehaviour" && c.ScriptFileId != 0 && c.ScriptGuid != null))
                {
                    string guid = comp.ScriptGuid!;
                    if (!options.KnownScriptGuids.Contains(guid))
                    {
                        findings.Add(new Finding("USV002", path, go.Id, $"unknown script GUID: {guid}"));
                    }
                }
            }

            // USV004: Rigidbody without collider
            if (components.Any(c => c.ClassName == "Rigidbody"))
            {
                bool hasCollider = HasColliderInTree(graph, go.Id);
                if (!hasCollider)
                {
                    findings.Add(new Finding("USV004", path, go.Id, "Rigidbody without any collider"));
                }
            }

            // Custom rules
            if (options.CustomRules != null)
            {
                foreach (var rule in options.CustomRules)
                {
                    findings.AddRange(rule.Validate(info));
                }
            }
        }

        return new SceneReport(findings, skippedPrefabObjects);
    }

    private static bool HasColliderInTree(Internal.SceneGraph graph, long gameObjectId)
    {
        var visited = new HashSet<long>();
        var pending = new Stack<long>();
        pending.Push(gameObjectId);
        while (pending.Count > 0)
        {
            long current = pending.Pop();
            if (!visited.Add(current))
            {
                continue;
            }

            var components = graph.GetComponentsForGameObject(current);
            if (components.Any(c => c.ClassName.EndsWith("Collider", StringComparison.Ordinal)))
            {
                return true;
            }

            long transformId = graph.GetTransformId(current);
            if (transformId == 0)
            {
                continue;
            }

            foreach (long childTransformId in graph.GetChildTransformIds(transformId))
            {
                long childGameObjectId = graph.GetGameObjectIdFromTransform(childTransformId);
                if (childGameObjectId != 0)
                {
                    pending.Push(childGameObjectId);
                }
            }
        }
        return false;
    }
}
