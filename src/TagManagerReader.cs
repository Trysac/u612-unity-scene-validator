using Trysac.UnitySceneValidator.Internal;

namespace Trysac.UnitySceneValidator;

/// <summary>Reads a ProjectSettings/TagManager.asset file to extract layer names.</summary>
public static class TagManagerReader
{
    /// <summary>Parses the TagManager asset text and returns a mapping of layer index to name.</summary>
    /// <param name="tagManagerText">The contents of TagManager.asset.</param>
    /// <returns>A dictionary with layer index (0-31) as key and layer name as value; empty strings indicate unused layers.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tagManagerText"/> is null.</exception>
    /// <exception cref="SceneFormatException">The text is not a valid YAML asset.</exception>
    public static Dictionary<int, string> Read(string tagManagerText)
    {
        Guard.NotNull(tagManagerText, nameof(tagManagerText));
        var parser = new SceneParser();
        var documents = parser.Parse(tagManagerText);
        if (documents.Count == 0 || documents[0].Body.Children.Count == 0)
        {
            throw new SceneFormatException();
        }

        var body = documents[0].Body;
        if (!body.Children.TryGetValue("TagManager", out var tagManagerNode) || tagManagerNode is not YamlMapping tagManager)
        {
            throw new SceneFormatException();
        }

        if (!tagManager.Children.TryGetValue("layers", out var layersNode) || layersNode is not YamlSequence layersSeq)
        {
            throw new SceneFormatException();
        }

        var result = new Dictionary<int, string>();
        int index = 0;
        foreach (var item in layersSeq.Items)
        {
            if (item is YamlScalar scalar)
            {
                result[index] = scalar.Value;
            }
            else
            {
                result[index] = string.Empty;
            }
            index++;
        }
        return result;
    }
}
