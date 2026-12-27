namespace Trysac.UnitySceneValidator;

/// <summary>A component attached to a GameObject.</summary>
public sealed class ComponentInfo
{
    /// <summary>Gets the component class name, e.g. "MonoBehaviour", "BoxCollider".</summary>
    public string ClassName { get; }

    /// <summary>Gets the file ID of the component.</summary>
    public long FileId { get; }

    /// <summary>For MonoBehaviour components, gets the script file ID (0 means missing script).</summary>
    public long ScriptFileId { get; }

    /// <summary>For MonoBehaviour components, gets the script GUID, or <see langword="null"/> if not set.</summary>
    public string? ScriptGuid { get; }

    internal ComponentInfo(string className, long fileId, long scriptFileId = 0, string? scriptGuid = null)
    {
        ClassName = className;
        FileId = fileId;
        ScriptFileId = scriptFileId;
        ScriptGuid = scriptGuid;
    }
}
