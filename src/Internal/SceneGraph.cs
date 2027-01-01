namespace Trysac.UnitySceneValidator.Internal;

internal sealed class SceneGraph
{
    private readonly Dictionary<long, GameObjectData> gameObjectsById = new();
    private readonly Dictionary<long, ComponentData> componentsById = new();
    private readonly Dictionary<long, TransformData> transformsById = new();
    private readonly List<GameObjectData> gameObjectsInOrder = new();

    public IReadOnlyList<GameObjectData> GameObjectsInOrder => gameObjectsInOrder;

    public static SceneGraph Build(IEnumerable<SceneDocument> documents, out int skippedPrefabObjects)
    {
        var graph = new SceneGraph();
        skippedPrefabObjects = 0;
        foreach (var doc in documents)
        {
            if (doc.IsStripped)
            {
                skippedPrefabObjects++;
                continue;
            }

            var className = doc.Body.Children.Keys.FirstOrDefault();
            if (className == null)
            {
                continue;
            }

            var innerMapping = doc.Body.Children[className] as YamlMapping;
            if (innerMapping == null)
            {
                continue;
            }

            switch (className)
            {
                case "GameObject":
                    graph.AddGameObject(doc.Anchor, innerMapping);
                    break;
                case "Transform":
                case "RectTransform":
                    graph.AddTransform(doc.Anchor, innerMapping);
                    break;
                default:
                    graph.AddComponent(doc.Anchor, className, innerMapping);
                    break;
            }
        }
        foreach (var transform in graph.transformsById.Values)
        {
            if (graph.gameObjectsById.TryGetValue(transform.GameObjectId, out var go))
            {
                go.TransformId = transform.Id;
            }
        }
        return graph;
    }

    private void AddGameObject(long id, YamlMapping mapping)
    {
        var data = new GameObjectData
        {
            Id = id,
            Name = GetString(mapping, "m_Name") ?? string.Empty,
            Layer = GetInt(mapping, "m_Layer") ?? 0,
            TransformId = GetLong(mapping, "m_Transform") ?? 0,
            ComponentIds = GetComponentIds(mapping, "m_Component")
        };
        gameObjectsById[id] = data;
        gameObjectsInOrder.Add(data);
    }

    private void AddTransform(long id, YamlMapping mapping)
    {
        var data = new TransformData
        {
            Id = id,
            GameObjectId = GetLong(mapping, "m_GameObject") ?? 0,
            FatherId = GetLong(mapping, "m_Father") ?? 0,
            ChildrenIds = GetComponentIds(mapping, "m_Children")
        };
        transformsById[id] = data;
    }

    private void AddComponent(long id, string className, YamlMapping mapping)
    {
        var comp = new ComponentData
        {
            Id = id,
            ClassName = className,
            GameObjectId = GetLong(mapping, "m_GameObject") ?? 0
        };
        if (className == "MonoBehaviour")
        {
            var scriptMapping = mapping.Children.TryGetValue("m_Script", out var scriptNode) ? scriptNode as YamlMapping : null;
            if (scriptMapping != null)
            {
                comp.ScriptFileId = GetLong(scriptMapping, "fileID") ?? 0;
                comp.ScriptGuid = GetString(scriptMapping, "guid");
            }
        }
        componentsById[id] = comp;
    }

    public string GetPath(long gameObjectId)
    {
        if (!gameObjectsById.TryGetValue(gameObjectId, out var go))
        {
            return string.Empty;
        }

        var names = new List<string> { go.Name };
        var visitedTransforms = new HashSet<long>();
        var visitedGameObjects = new HashSet<long> { go.Id };
        long transformId = go.TransformId;
        while (transformId != 0 && visitedTransforms.Add(transformId) && transformsById.TryGetValue(transformId, out var transform))
        {
            long fatherId = transform.FatherId;
            if (fatherId == 0 || !transformsById.TryGetValue(fatherId, out var fatherTransform))
            {
                break;
            }

            if (!gameObjectsById.TryGetValue(fatherTransform.GameObjectId, out var fatherGo) || !visitedGameObjects.Add(fatherGo.Id))
            {
                break;
            }

            names.Add(fatherGo.Name);
            transformId = fatherId;
        }
        names.Reverse();
        return string.Join('/', names);
    }

    public IReadOnlyList<ComponentData> GetComponentsForGameObject(long gameObjectId)
    {
        if (!gameObjectsById.TryGetValue(gameObjectId, out var go))
        {
            return Array.Empty<ComponentData>();
        }

        return go.ComponentIds
            .Select(id => componentsById.TryGetValue(id, out var comp) ? comp : null)
            .Where(c => c != null)
            .Select(c => c!)
            .ToList();
    }

    public long GetTransformId(long gameObjectId)
    {
        return gameObjectsById.TryGetValue(gameObjectId, out var go) ? go.TransformId : 0;
    }

    public IReadOnlyList<long> GetChildTransformIds(long transformId)
    {
        return transformsById.TryGetValue(transformId, out var transform) ? transform.ChildrenIds : Array.Empty<long>();
    }

    public long GetGameObjectIdFromTransform(long transformId)
    {
        return transformsById.TryGetValue(transformId, out var transform) ? transform.GameObjectId : 0;
    }

    private static string? GetString(YamlMapping mapping, string key)
    {
        if (mapping.Children.TryGetValue(key, out var node) && node is YamlScalar scalar)
        {
            return scalar.Value;
        }

        return null;
    }

    private static int? GetInt(YamlMapping mapping, string key)
    {
        if (GetLong(mapping, key) is not long val)
        {
            return null;
        }

        if (val < int.MinValue || val > int.MaxValue)
        {
            throw new SceneFormatException("the scene has a value of " + key + " out of range");
        }

        return (int)val;
    }

    private static long? GetLong(YamlMapping mapping, string key)
    {
        if (mapping.Children.TryGetValue(key, out var node))
        {
            if (node is YamlScalar scalar)
            {
                if (long.TryParse(scalar.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long val))
                {
                    return val;
                }
            }
            else if (node is YamlMapping map && map.Children.TryGetValue("fileID", out var fileIdNode) && fileIdNode is YamlScalar fileScalar)
            {
                if (long.TryParse(fileScalar.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long val))
                {
                    return val;
                }
            }
        }
        return null;
    }

    private static List<long> GetComponentIds(YamlMapping mapping, string key)
    {
        var ids = new List<long>();
        if (mapping.Children.TryGetValue(key, out var node))
        {
            if (node is YamlSequence seq)
            {
                foreach (var item in seq.Items)
                {
                    if (item is not YamlMapping map)
                    {
                        continue;
                    }

                    if (map.Children.TryGetValue("fileID", out var fileNode) && fileNode is YamlScalar fileScalar)
                    {
                        if (long.TryParse(fileScalar.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long val))
                        {
                            ids.Add(val);
                        }
                    }
                    else if (map.Children.TryGetValue("component", out var compNode) && compNode is YamlMapping compMap &&
                             compMap.Children.TryGetValue("fileID", out var compFileNode) && compFileNode is YamlScalar compScalar)
                    {
                        if (long.TryParse(compScalar.Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long val))
                        {
                            ids.Add(val);
                        }
                    }
                }
            }
        }
        return ids;
    }
}

internal sealed class GameObjectData
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Layer { get; set; }
    public long TransformId { get; set; }
    public List<long> ComponentIds { get; set; } = new();
}

internal sealed class ComponentData
{
    public long Id { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public long GameObjectId { get; set; }
    public long ScriptFileId { get; set; }
    public string? ScriptGuid { get; set; }
}

internal sealed class TransformData
{
    public long Id { get; set; }
    public long GameObjectId { get; set; }
    public long FatherId { get; set; }
    public List<long> ChildrenIds { get; set; } = new();
}
