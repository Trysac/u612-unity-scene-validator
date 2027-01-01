namespace Trysac.UnitySceneValidator;

/// <summary>Reads layer names from ProjectSettings/TagManager.asset.</summary>
public static class ProjectLayers
{
    private const int MaxLayers = 32;
    private const long MaxFileBytes = 1024 * 1024;

    /// <summary>Parses the layers list of a TagManager asset; unnamed layers are left out.</summary>
    /// <param name="text">The asset text.</param>
    /// <returns>Layer index to name.</returns>
    public static IReadOnlyDictionary<int, string> Parse(string text)
    {
        Guard.NotNull(text, nameof(text));
        var result = new Dictionary<int, string>();
        bool inLayers = false;
        int index = 0;
        foreach (var raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (!inLayers)
            {
                inLayers = line == "layers:";
                continue;
            }

            if (!line.StartsWith('-') || index >= MaxLayers)
            {
                break;
            }

            string name = line[1..].Trim();
            if (name.Length > 0)
            {
                result[index] = name;
            }

            index++;
        }

        return result;
    }

    /// <summary>Reads the layer names of a project.</summary>
    /// <param name="projectRoot">The Unity project root.</param>
    /// <returns>Layer names, or null when ProjectSettings/TagManager.asset does not exist.</returns>
    /// <exception cref="InvalidDataException">The file is larger than 1 MiB.</exception>
    public static IReadOnlyDictionary<int, string>? Read(string projectRoot)
    {
        Guard.NotNullOrEmpty(projectRoot, nameof(projectRoot));
        string path = Path.Combine(projectRoot, "ProjectSettings", "TagManager.asset");
        if (!File.Exists(path))
        {
            return null;
        }

        if (new FileInfo(path).Length > MaxFileBytes)
        {
            throw new InvalidDataException("TagManager.asset is too large");
        }

        return Parse(File.ReadAllText(path));
    }
}
