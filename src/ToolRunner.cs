using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trysac.UnitySceneValidator;

/// <summary>The logic of the <c>unity-scene-validator</c> command.</summary>
public static class ToolRunner
{
    /// <summary>Tool name written to reports.</summary>
    public const string ToolName = "unity-scene-validator";

    /// <summary>Tool version written to reports.</summary>
    public const string ToolVersion = "0.1.0";

    private const string Usage = "usage: unity-scene-validator --project <dir> --limits <file> --json <file> [--scene <file>]...";
    private const long MaxSceneBytes = 64L * 1024 * 1024;
    private const long MaxLimitsBytes = 1024 * 1024;
    private const int MaxScenes = 10_000;
    private static readonly string[] RuleIds = { "USV001", "USV002", "USV003", "USV004" };
    private static readonly UTF8Encoding Utf8 = new(false);
    private static readonly IReadOnlyDictionary<int, string> DefaultLayers = new Dictionary<int, string>
    {
        [0] = "Default",
        [1] = "TransparentFX",
        [2] = "Ignore Raycast",
        [4] = "Water",
        [5] = "UI",
    };

    /// <summary>Runs the command.</summary>
    /// <param name="args">Arguments: --project, --limits, --json and optional repeated --scene.</param>
    /// <param name="stdout">Receives the readable summary.</param>
    /// <param name="stderr">Receives usage and configuration errors.</param>
    /// <param name="clock">Supplies the report date.</param>
    /// <returns>0 pass, 1 error findings, 2 usage or configuration error, 3 nothing measured.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr, Func<DateTimeOffset> clock)
    {
        Guard.NotNull(args, nameof(args));
        Guard.NotNull(stdout, nameof(stdout));
        Guard.NotNull(stderr, nameof(stderr));
        Guard.NotNull(clock, nameof(clock));
        try
        {
            return Execute(args, stdout, clock);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException || ex is NotSupportedException || ex is FormatException || ex is OverflowException || ex is RegexMatchTimeoutException)
        {
            stderr.WriteLine("error: " + ToolReportJson.Clip(ex.Message, 200));
            stderr.WriteLine(Usage);
            return 2;
        }
    }

    private static int Execute(IReadOnlyList<string> args, TextWriter stdout, Func<DateTimeOffset> clock)
    {
        var options = ParseArgs(args);
        string root = Path.GetFullPath(options.Project!);
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException("project folder not found: " + ToolReportJson.Clip(options.Project!, 100));
        }

        var limitsInfo = new FileInfo(options.Limits!);
        if (!limitsInfo.Exists)
        {
            throw new FileNotFoundException("limits file not found: " + ToolReportJson.Clip(options.Limits!, 100));
        }

        if (limitsInfo.Length > MaxLimitsBytes)
        {
            throw new InvalidDataException("limits file is too large");
        }

        byte[] limitsBytes = File.ReadAllBytes(options.Limits!);
        string configSha = Sha256Hex(limitsBytes);
        var limits = ParseLimits(Utf8.GetString(limitsBytes));
        var scenes = FindScenes(root, options.Scenes);

        var findings = new List<ReportFinding>();
        var index = ProjectIndex.Build(root);
        foreach (var folder in index.MissingFolders)
        {
            findings.Add(new ReportFinding("project-folder-missing", ReportFinding.Info, folder, null, null, "folder " + folder + " not found; its script GUIDs are not indexed"));
        }

        var layers = ProjectLayers.Read(root);
        if (layers == null)
        {
            findings.Add(new ReportFinding("project-file-missing", ReportFinding.Info, "ProjectSettings/TagManager.asset", null, null, "file ProjectSettings/TagManager.asset not found; built-in layer names are used"));
            layers = DefaultLayers;
        }

        foreach (var rule in RuleIds)
        {
            if (!limits.ContainsKey(rule))
            {
                findings.Add(new ReportFinding("no-limit", ReportFinding.Error, rule, null, null, "no limit for " + rule + " in the limits file"));
            }
        }

        var validatorOptions = new SceneValidatorOptions { LayerNames = layers, KnownScriptGuids = index.Guids };
        var inputs = new List<ReportInput>();
        foreach (var scenePath in scenes)
        {
            if (new FileInfo(scenePath).Length > MaxSceneBytes)
            {
                throw new InvalidDataException("scene file is too large");
            }

            byte[] bytes = File.ReadAllBytes(scenePath);
            string rel = Relative(root, scenePath);
            inputs.Add(new ReportInput(ToolReportJson.Clip(rel, 300), Sha256Hex(bytes)));
            SceneReport report;
            try
            {
                report = SceneValidator.Validate(Utf8.GetString(bytes), validatorOptions);
            }
            catch (SceneFormatException ex)
            {
                findings.Add(new ReportFinding("scene-format", ReportFinding.Error, rel, null, null, ex.Message));
                continue;
            }

            foreach (var group in report.Findings.GroupBy(f => f.RuleId))
            {
                bool hasLimit = limits.TryGetValue(group.Key, out long max);
                long count = group.LongCount();
                if (count <= max)
                {
                    string allowed = count.ToString(CultureInfo.InvariantCulture) + " finding(s) of " + group.Key + " within the limit of " + max.ToString(CultureInfo.InvariantCulture);
                    findings.Add(new ReportFinding(group.Key, ReportFinding.Info, rel, count, max, allowed));
                    continue;
                }

                foreach (var f in group)
                {
                    findings.Add(new ReportFinding(f.RuleId, ReportFinding.Error, rel + ":" + f.GameObjectPath, count, hasLimit ? max : null, f.Message));
                }
            }
        }

        int errors = findings.Count(f => f.Severity == ReportFinding.Error);
        int infos = findings.Count - errors;
        string verdict;
        int code;
        if (scenes.Count == 0)
        {
            verdict = ToolReport.NotMeasured;
            code = 3;
        }
        else if (errors > 0)
        {
            verdict = ToolReport.Fail;
            code = 1;
        }
        else
        {
            verdict = ToolReport.Pass;
            code = 0;
        }

        string summary = $"{scenes.Count} scene(s) checked, {errors} error(s), {infos} info; verdict {verdict}";
        var result = new ToolReport(ToolName, ToolVersion, clock(), inputs, configSha, verdict, findings, summary);
        string json = ToolReportJson.Serialize(result);
        string jsonFull = Path.GetFullPath(options.Json!);
        Directory.CreateDirectory(Path.GetDirectoryName(jsonFull)!);
        File.WriteAllText(jsonFull, json, Utf8);

        foreach (var f in findings)
        {
            stdout.WriteLine(f.Severity + " " + f.Rule + " " + f.Subject + ": " + f.Message);
        }

        stdout.WriteLine(summary);
        return code;
    }

    private static CliOptions ParseArgs(IReadOnlyList<string> args)
    {
        var o = new CliOptions();
        for (int i = 0; i < args.Count; i++)
        {
            string name = args[i];
            if (name != "--project" && name != "--limits" && name != "--json" && name != "--scene")
            {
                throw new ArgumentException("unknown argument: " + ToolReportJson.Clip(name, 50));
            }

            if (i + 1 >= args.Count)
            {
                throw new ArgumentException("missing value for " + name);
            }

            string value = args[++i];
            if (value.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException("missing value for " + name);
            }

            if (name == "--project")
            {
                o.Project = value;
            }
            else if (name == "--limits")
            {
                o.Limits = value;
            }
            else if (name == "--json")
            {
                o.Json = value;
            }
            else
            {
                o.Scenes.Add(value);
            }
        }

        if (o.Project == null || o.Limits == null || o.Json == null)
        {
            throw new ArgumentException("--project, --limits and --json are required");
        }

        return o;
    }

    private static Dictionary<string, long> ParseLimits(string text)
    {
        var limits = new Dictionary<string, long>(StringComparer.Ordinal);
        try
        {
            using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = 4 });
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("limits file must be a JSON object");
            }

            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind != JsonValueKind.Number || !prop.Value.TryGetInt64(out long n) || n < 0)
                {
                    throw new InvalidDataException("every limit must be a non-negative integer");
                }

                limits[prop.Name] = n;
            }
        }
        catch (JsonException)
        {
            throw new InvalidDataException("limits file is not valid JSON");
        }

        return limits;
    }

    private static List<string> FindScenes(string root, List<string> sceneArgs)
    {
        var result = new List<string>();
        if (sceneArgs.Count > 0)
        {
            foreach (var s in sceneArgs)
            {
                string full = Path.GetFullPath(s);
                if (!File.Exists(full))
                {
                    throw new FileNotFoundException("scene file not found: " + ToolReportJson.Clip(s, 100));
                }

                result.Add(full);
            }
        }
        else
        {
            string assets = Path.Combine(root, "Assets");
            if (Directory.Exists(assets))
            {
                result.AddRange(Directory.EnumerateFiles(assets, "*.unity", SearchOption.AllDirectories));
            }
        }

        var unique = result.Distinct(StringComparer.Ordinal).ToList();
        unique.Sort(StringComparer.Ordinal);
        if (unique.Count > MaxScenes)
        {
            throw new InvalidDataException("too many scene files");
        }

        return unique;
    }

    private static string Relative(string root, string full)
    {
        string rel = Path.GetRelativePath(root, full);
        if (rel.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(rel))
        {
            rel = Path.GetFileName(full);
        }

        return rel.Replace('\\', '/');
    }

    private static string Sha256Hex(byte[] bytes)
    {
#if NET5_0_OR_GREATER
        var hash = SHA256.HashData(bytes);
#else
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(bytes);
#endif
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
        {
            sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }

    private sealed class CliOptions
    {
        public string? Project { get; set; }

        public string? Limits { get; set; }

        public string? Json { get; set; }

        public List<string> Scenes { get; } = new();
    }
}
