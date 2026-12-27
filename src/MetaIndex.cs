using System.Text.RegularExpressions;

namespace Trysac.UnitySceneValidator;

/// <summary>Index of script GUIDs from .cs.meta files.</summary>
public sealed class MetaIndex
{
    private readonly HashSet<string> _guids = new();

    /// <summary>GUIDs found in the scanned .cs.meta files.</summary>
    public IReadOnlySet<string> Guids => _guids;

    private MetaIndex() { }

    /// <summary>Scans a directory recursively for .cs.meta files and builds the index.</summary>
    /// <param name="directoryPath">The directory to scan.</param>
    /// <returns>A <see cref="MetaIndex"/> containing all found GUIDs.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="directoryPath"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="directoryPath"/> is empty.</exception>
    /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
    public static MetaIndex FromDirectory(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(directoryPath);
        if (!Directory.Exists(directoryPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {directoryPath}");
        }

        var index = new MetaIndex();
        foreach (var metaFile in Directory.EnumerateFiles(directoryPath, "*.cs.meta", SearchOption.AllDirectories))
        {
            var guid = ExtractGuidFromMetaFile(metaFile);
            if (guid != null)
            {
                index._guids.Add(guid);
            }
        }
        return index;
    }

    private static string? ExtractGuidFromMetaFile(string metaFilePath)
    {
        try
        {
            var lines = File.ReadAllLines(metaFilePath);
            foreach (var line in lines)
            {
                var match = Regex.Match(line, @"^guid:\s*(\S+)\s*$");
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }
        }
        catch
        {
            // ignore malformed meta files
        }
        return null;
    }
}
