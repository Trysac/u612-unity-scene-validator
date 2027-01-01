using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class TestProject : IDisposable
{
    public TestProject()
    {
        Root = Path.Combine(Path.GetTempPath(), "usv-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string Write(string relative, string content)
    {
        string full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    public void AddScript(string folder, string name, string scriptId)
    {
        Write(folder + "/" + name + ".cs.meta", "fileFormatVersion: 2\nguid: " + scriptId + "\nMonoImporter:\n");
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, true);
        }
    }
}

public sealed class FindingView
{
    public FindingView(string rule, string severity, string subject, string message, JsonValueKind valueKind, JsonValueKind limitKind)
    {
        Rule = rule;
        Severity = severity;
        Subject = subject;
        Message = message;
        ValueKind = valueKind;
        LimitKind = limitKind;
    }

    public string Rule { get; }

    public string Severity { get; }

    public string Subject { get; }

    public string Message { get; }

    public JsonValueKind ValueKind { get; }

    public JsonValueKind LimitKind { get; }
}

public sealed class RunResult
{
    public int Code { get; set; }

    public string Out { get; set; } = string.Empty;

    public string Err { get; set; } = string.Empty;

    public string Verdict { get; set; } = string.Empty;

    public string ConfigSha { get; set; } = string.Empty;

    public string Date { get; set; } = string.Empty;

    public List<FindingView> Findings { get; } = new();

    public List<string> InputPaths { get; } = new();

    public List<string> InputShas { get; } = new();
}

internal static class TestSupport
{
    public const string AllLimits = "{\"USV001\":0,\"USV002\":0,\"USV003\":0,\"USV004\":0}";
    public const string PlayerGuid = "11111111111111111111111111111111";
    public const string CacheGuid = "33333333333333333333333333333333";

    public static readonly DateTimeOffset FixedNow = new(2025, 1, 2, 3, 4, 5, TimeSpan.Zero);

    public static string SourceDir([CallerFilePath] string file = "")
    {
        return Path.GetDirectoryName(file)!;
    }

    public static string RepoRoot()
    {
        return Path.GetDirectoryName(SourceDir())!;
    }

    public static string ReadFixture(string name)
    {
        return File.ReadAllText(Path.Combine(SourceDir(), "fixtures", "scenes", name));
    }

    public static string TagManager()
    {
        var sb = new StringBuilder("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!78 &1\nTagManager:\n  serializedVersion: 2\n  tags: []\n  layers:\n");
        for (int i = 0; i < 32; i++)
        {
            string name = i switch
            {
                0 => "Default",
                1 => "TransparentFX",
                2 => "Ignore Raycast",
                4 => "Water",
                5 => "UI",
                8 => "Player",
                _ => string.Empty,
            };
            sb.Append("  - ").Append(name).Append('\n');
        }

        sb.Append("  m_SortingLayers:\n  - name: Default\n");
        return sb.ToString();
    }

    public static TestProject NewProject(string sceneText, bool withPackages = true)
    {
        var p = new TestProject();
        p.Write("Assets/Scenes/Main.unity", sceneText);
        p.AddScript("Assets/Scripts", "Player", PlayerGuid);
        p.Write("ProjectSettings/TagManager.asset", TagManager());
        if (withPackages)
        {
            p.AddScript("Packages/com.test/Runtime", "Tool", "44444444444444444444444444444444");
            p.AddScript("Library/PackageCache/com.unity.render-pipelines.universal@17/Runtime", "UniversalAdditionalCameraData", CacheGuid);
        }

        return p;
    }

    public static RunResult Run(TestProject p, IReadOnlyList<string>? extra = null, string? limitsJson = null)
    {
        string limitsPath = p.Write("limits.json", limitsJson ?? AllLimits);
        string jsonPath = Path.Combine(p.Root, "out", "report.json");
        var args = new List<string> { "--project", p.Root, "--limits", limitsPath, "--json", jsonPath };
        if (extra != null)
        {
            args.AddRange(extra);
        }

        using var so = new StringWriter();
        using var se = new StringWriter();
        var result = new RunResult { Code = ToolRunner.Run(args, so, se, () => FixedNow), Out = so.ToString(), Err = se.ToString() };
        if (result.Code == 2)
        {
            Assert.False(File.Exists(jsonPath));
            return result;
        }

        string json = File.ReadAllText(jsonPath);
        Assert.Empty(SchemaCheck.Errors(json));
        Parse(json, result);
        return result;
    }

    public static void Parse(string json, RunResult result)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        result.Verdict = root.GetProperty("verdict").GetString()!;
        result.ConfigSha = root.GetProperty("config_sha256").GetString()!;
        result.Date = root.GetProperty("date").GetString()!;
        foreach (var i in root.GetProperty("inputs").EnumerateArray())
        {
            result.InputPaths.Add(i.GetProperty("path").GetString()!);
            result.InputShas.Add(i.GetProperty("sha256").GetString()!);
        }

        foreach (var f in root.GetProperty("findings").EnumerateArray())
        {
            result.Findings.Add(new FindingView(
                f.GetProperty("rule").GetString()!,
                f.GetProperty("severity").GetString()!,
                f.GetProperty("subject").GetString()!,
                f.GetProperty("message").GetString()!,
                f.GetProperty("value").ValueKind,
                f.GetProperty("limit").ValueKind));
        }
    }

    public static string Sha(string path)
    {
        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    }
}
