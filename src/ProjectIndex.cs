using System.Text.RegularExpressions;

namespace Trysac.UnitySceneValidator;

/// <summary>GUIDs indexed from the .meta files of the Assets, Packages and Library/PackageCache folders of a Unity project.</summary>
public sealed class ProjectIndex
{
    private const long MaxMetaBytes = 65536;
    private const int MaxMetaFiles = 1_000_000;
    private static readonly string[] FolderNames = { "Assets", "Packages", "Library/PackageCache" };
    private static readonly Regex GuidLine = new(@"\Aguid:\s*([0-9a-f]{32})\s*\z", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private readonly HashSet<string> _guids = new(StringComparer.Ordinal);
    private readonly List<string> _missing = new();

    private ProjectIndex()
    {
    }

    /// <summary>GUIDs found in the .meta files of the three folders.</summary>
    public ISet<string> Guids => _guids;

    /// <summary>The folders (relative to the project root) that do not exist.</summary>
    public IReadOnlyList<string> MissingFolders => _missing;

    /// <summary>Builds one index from the .meta files of Assets, Packages and Library/PackageCache.</summary>
    /// <param name="projectRoot">The Unity project root.</param>
    /// <returns>The index; folders that do not exist are listed in <see cref="MissingFolders"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="projectRoot"/> is null or empty.</exception>
    /// <exception cref="DirectoryNotFoundException">The project root does not exist.</exception>
    /// <exception cref="InvalidDataException">The project holds more than one million .meta files.</exception>
    public static ProjectIndex Build(string projectRoot)
    {
        Guard.NotNullOrEmpty(projectRoot, nameof(projectRoot));
        if (!Directory.Exists(projectRoot))
        {
            throw new DirectoryNotFoundException("project folder not found");
        }

        var index = new ProjectIndex();
        int files = 0;
        foreach (var folder in FolderNames)
        {
            string full = Path.Combine(projectRoot, folder);
            if (!Directory.Exists(full))
            {
                index._missing.Add(folder);
                continue;
            }

            foreach (var meta in Directory.EnumerateFiles(full, "*.meta", SearchOption.AllDirectories))
            {
                files++;
                if (files > MaxMetaFiles)
                {
                    throw new InvalidDataException("too many .meta files");
                }

                string? guid = ReadGuid(meta);
                if (guid != null)
                {
                    index._guids.Add(guid);
                }
            }
        }

        return index;
    }

    private static string? ReadGuid(string path)
    {
        if (new FileInfo(path).Length > MaxMetaBytes)
        {
            return null;
        }

        foreach (var line in File.ReadLines(path))
        {
            var match = GuidLine.Match(line);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        return null;
    }
}
