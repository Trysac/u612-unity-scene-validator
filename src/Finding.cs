namespace Trysac.UnitySceneValidator;

/// <summary>A single validation issue.</summary>
public sealed class Finding
{
    /// <summary>Gets the rule identifier, e.g. USV001.</summary>
    public string RuleId { get; }

    /// <summary>Gets the path of the GameObject that produced the finding, using '/' as separator.</summary>
    public string GameObjectPath { get; }

    /// <summary>Gets the file ID of the GameObject in the scene.</summary>
    public long FileId { get; }

    /// <summary>Gets a human-readable description of the issue.</summary>
    public string Message { get; }

    /// <summary>Initializes a new instance of the <see cref="Finding"/> class.</summary>
    /// <param name="ruleId">The rule identifier.</param>
    /// <param name="gameObjectPath">The GameObject path.</param>
    /// <param name="fileId">The file ID.</param>
    /// <param name="message">The message.</param>
    public Finding(string ruleId, string gameObjectPath, long fileId, string message)
    {
        RuleId = ruleId;
        GameObjectPath = gameObjectPath;
        FileId = fileId;
        Message = message;
    }
}
