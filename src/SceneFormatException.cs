namespace Trysac.UnitySceneValidator;

/// <summary>Thrown when the scene file is not in Unity's text YAML format.</summary>
public sealed class SceneFormatException : Exception
{
    /// <summary>Initializes a new instance with the required message.</summary>
    public SceneFormatException() : base("the scene is not in text format; use Force Text") { }

    internal SceneFormatException(string message) : base(message) { }
}
