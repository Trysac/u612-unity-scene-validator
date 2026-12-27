namespace Trysac.UnitySceneValidator;

/// <summary>Information about a GameObject exposed to custom rules.</summary>
public sealed class GameObjectInfo
{
    /// <summary>Gets the name of the GameObject.</summary>
    public string Name { get; }

    /// <summary>Gets the layer index.</summary>
    public int Layer { get; }

    /// <summary>Gets the path of the GameObject in the hierarchy, using '/' as separator.</summary>
    public string Path { get; }

    /// <summary>Gets the file ID of the GameObject.</summary>
    public long FileId { get; }

    /// <summary>Gets the components attached to the GameObject.</summary>
    public IReadOnlyList<ComponentInfo> Components { get; }

    internal GameObjectInfo(string name, int layer, string path, long fileId, IReadOnlyList<ComponentInfo> components)
    {
        Name = name;
        Layer = layer;
        Path = path;
        FileId = fileId;
        Components = components;
    }
}
