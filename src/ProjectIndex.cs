using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trysac.UnitySceneValidator;

/// <summary>GUIDs indexed from the .meta files of a Unity project: Assets, Packages, Library/PackageCache and the folders that Packages/manifest.json links with <c>file:</c>.</summary>
public sealed class ProjectIndex
{
    private const long MaxMetaBytes = 65536;
    private const int MaxMetaFiles = 1_000_000;
    private const long MaxManifestBytes = 1024 * 1024;
    private static readonly string[] FolderNames = { "Assets", "Packages", "Library/PackageCache" };
    private static readonly Regex GuidLine = new(@"\Aguid:\s*([0-9a-f]{32})\s*\z", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private readonly HashSet<string> _guids = new(StringComparer.Ordinal);
    private readonly List<string> _missing = new();

    private ProjectIndex()
    {
    }

    /// <summary>GUIDs found in the .meta files of the indexed folders.</summary>
    public ISet<string> Guids => _guids;

    /// <summary>The folders that do not exist, relative to the project root; a linked package is named <c>Packages/&lt;name&gt;</c>.</summary>
    public IReadOnlyList<string> MissingFolders => _missing;

    /// <summary>Builds one index from the .meta files of Assets, Packages, Library/PackageCache and the linked packages.</summary>
    /// <param name="projectRoot">The Unity project root.</param>
    /// <returns>The index; folders that do not exist are listed in <see cref="MissingFolders"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="projectRoot"/> is null or empty.</exception>
    /// <exception cref="DirectoryNotFoundException">The project root does not exist.</exception>
    /// <exception cref="InvalidDataException">The project holds more than one million .meta files, or Packages/manifest.json is too large or not valid JSON.</exception>
    public static ProjectIndex Build(string projectRoot)
    {
        Guard.NotNullOrEmpty(projectRoot, nameof(projectRoot));
        if (!Directory.Exists(projectRoot))
        {
            throw new DirectoryNotFoundException("project folder not found");
        }

        var index = new ProjectIndex();
        int files = 0;
        var folders = FolderNames.Select(name => (Name: name, Full: Path.Combine(projectRoot, name))).ToList();
        folders.AddRange(LinkedPackages(projectRoot));
        foreach (var (folder, full) in folders)
        {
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

    private static List<(string Name, string Full)> LinkedPackages(string projectRoot)
    {
        var linked = new List<(string Name, string Full)>();
        string packages = Path.Combine(projectRoot, "Packages");
        string manifest = Path.Combine(packages, "manifest.json");
        if (!File.Exists(manifest))
        {
            return linked;
        }

        if (new FileInfo(manifest).Length > MaxManifestBytes)
        {
            throw new InvalidDataException("Packages/manifest.json is too large");
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("dependencies", out var dependencies)
                || dependencies.ValueKind != JsonValueKind.Object)
            {
                return linked;
            }

            foreach (var dependency in dependencies.EnumerateObject())
            {
                string? source = dependency.Value.ValueKind == JsonValueKind.String ? dependency.Value.GetString() : null;
                if (source == null || !source.StartsWith("file:", StringComparison.Ordinal))
                {
                    continue;
                }

                // Unity unpacks a linked archive into Library/PackageCache, which is indexed already.
                if (source.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase) || source.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                linked.Add(("Packages/" + dependency.Name, Path.GetFullPath(Path.Combine(packages, source.Substring("file:".Length)))));
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Packages/manifest.json is not valid JSON", ex);
        }

        return linked;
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
