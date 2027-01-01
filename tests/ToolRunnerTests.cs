using System.Text.Json;
using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class ToolRunnerTests
{
    [Fact]
    public void CorrectSceneExitsZeroWithPassAndHashedInputs()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        var r = TestSupport.Run(p);

        Assert.Equal(0, r.Code);
        Assert.Equal("pass", r.Verdict);
        Assert.Empty(r.Findings);
        Assert.Equal("2025-01-02T03:04:05Z", r.Date);
        Assert.Equal("Assets/Scenes/Main.unity", Assert.Single(r.InputPaths));
        Assert.Equal(TestSupport.Sha(Path.Combine(p.Root, "Assets", "Scenes", "Main.unity")), Assert.Single(r.InputShas));
        Assert.Equal(TestSupport.Sha(Path.Combine(p.Root, "limits.json")), r.ConfigSha);
        Assert.Contains("verdict pass", r.Out, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("missing-script.scene.txt", "USV001")]
    [InlineData("unknown-guid.scene.txt", "USV002")]
    [InlineData("unnamed-layer.scene.txt", "USV003")]
    [InlineData("rigidbody-no-collider.scene.txt", "USV004")]
    public void EachDefectIsFoundOnceAsAnErrorAndExitsOne(string fixture, string rule)
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture(fixture));
        var r = TestSupport.Run(p);

        Assert.Equal(1, r.Code);
        Assert.Equal("fail", r.Verdict);
        var finding = Assert.Single(r.Findings, f => f.Severity == "error");
        Assert.Equal(rule, finding.Rule);
        Assert.Equal(JsonValueKind.Number, finding.ValueKind);
        Assert.Equal(JsonValueKind.Number, finding.LimitKind);
        Assert.Contains("Assets/Scenes/Main.unity:", finding.Subject, StringComparison.Ordinal);
    }

    [Fact]
    public void ScriptGuidOnlyInPackageCacheIsNotReported()
    {
        string scene = TestSupport.ReadFixture("correct.scene.txt").Replace(TestSupport.PlayerGuid, TestSupport.CacheGuid, StringComparison.Ordinal);
        using var p = TestSupport.NewProject(scene);
        var r = TestSupport.Run(p);

        Assert.Equal(0, r.Code);
        Assert.Empty(r.Findings);
    }

    [Fact]
    public void ScriptGuidInAPackageLinkedFromOutsideTheProjectIsNotReported()
    {
        const string Guid = "0123456789abcdef0123456789abcdef";
        string scene = TestSupport.ReadFixture("unknown-guid.scene.txt");
        string used = System.Text.RegularExpressions.Regex.Match(scene, "m_Script:.*guid: ([0-9a-f]{32})").Groups[1].Value;
        using var p = TestSupport.NewProject(scene.Replace(used, Guid, StringComparison.Ordinal));
        using var outside = new TestProject();
        outside.Write("Runtime/A.cs.meta", "fileFormatVersion: 2\nguid: " + Guid + "\n");
        Assert.Contains(TestSupport.Run(p).Findings, f => f.Rule == "USV002");

        string link = outside.Root.Replace('\\', '/');
        p.Write("Packages/manifest.json", "{\"dependencies\":{\"com.acme.linked\":\"file:" + link + "\",\"com.acme.gone\":\"file:../gone\",\"com.acme.archive\":\"file:a.tgz\",\"com.acme.normal\":\"1.0.0\"}}");
        var r = TestSupport.Run(p);

        Assert.DoesNotContain(r.Findings, f => f.Rule == "USV002");
        Assert.Contains(r.Findings, f => f.Rule == "project-folder-missing" && f.Message.Contains("Packages/com.acme.gone", StringComparison.Ordinal));
        Assert.DoesNotContain(r.Findings, f => f.Message.Contains("com.acme.archive", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("--- !u!1 &", "--- !u!99999999999 &")]
    [InlineData("m_Layer: 0", "m_Layer: 4294967296")]
    public void NumberOutOfRangeIsASceneFormatFinding(string from, string to)
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt").Replace(from, to, StringComparison.Ordinal));

        var r = TestSupport.Run(p);

        Assert.Equal(1, r.Code);
        Assert.Contains(r.Findings, f => f.Severity == "error" && f.Message.Contains("out of range", StringComparison.Ordinal));
    }

    [Fact]
    public void BrokenPackageManifestExitsTwo()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        p.Write("Packages/manifest.json", "{");

        Assert.Equal(2, TestSupport.Run(p).Code);
    }

    [Fact]
    public void ScriptGuidOfAMissingPackageCacheIsReported()
    {
        string scene = TestSupport.ReadFixture("correct.scene.txt").Replace(TestSupport.PlayerGuid, TestSupport.CacheGuid, StringComparison.Ordinal);
        using var p = TestSupport.NewProject(scene, withPackages: false);
        var r = TestSupport.Run(p);

        Assert.Equal(1, r.Code);
        Assert.Contains(r.Findings, f => f.Rule == "USV002");
    }

    [Fact]
    public void MissingPackagesAndPackageCacheGiveInfoFindingsAndStillPass()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"), withPackages: false);
        var r = TestSupport.Run(p);

        Assert.Equal(0, r.Code);
        Assert.Equal("pass", r.Verdict);
        Assert.Contains(r.Findings, f => f.Severity == "info" && f.Subject == "Packages" && f.Message.Contains("Packages", StringComparison.Ordinal));
        Assert.Contains(r.Findings, f => f.Severity == "info" && f.Subject == "Library/PackageCache" && f.Message.Contains("Library/PackageCache", StringComparison.Ordinal));
    }

    [Fact]
    public void MissingTagManagerGivesInfoAndUsesBuiltInLayers()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        File.Delete(Path.Combine(p.Root, "ProjectSettings", "TagManager.asset"));
        var r = TestSupport.Run(p);

        Assert.Equal(0, r.Code);
        Assert.Contains(r.Findings, f => f.Severity == "info" && f.Subject == "ProjectSettings/TagManager.asset");
    }

    [Fact]
    public void NoSceneExitsThreeWithNotMeasured()
    {
        using var p = TestSupport.NewProject("x");
        File.Delete(Path.Combine(p.Root, "Assets", "Scenes", "Main.unity"));
        var r = TestSupport.Run(p);

        Assert.Equal(3, r.Code);
        Assert.Equal("not_measured", r.Verdict);
        Assert.Empty(r.InputPaths);
    }

    [Fact]
    public void ProjectWithoutAssetsExitsThree()
    {
        using var p = new TestProject();
        var r = TestSupport.Run(p);

        Assert.Equal(3, r.Code);
        Assert.Contains(r.Findings, f => f.Subject == "Assets");
    }

    [Fact]
    public void RuleWithoutLimitIsReportedAsNoLimitErrorWithNullMeasures()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        var r = TestSupport.Run(p, null, "{\"USV001\":0,\"USV002\":0,\"USV003\":0}");

        Assert.Equal(1, r.Code);
        var f = Assert.Single(r.Findings);
        Assert.Equal("no-limit", f.Rule);
        Assert.Equal("error", f.Severity);
        Assert.Equal("USV004", f.Subject);
        Assert.Equal(JsonValueKind.Null, f.ValueKind);
        Assert.Equal(JsonValueKind.Null, f.LimitKind);
    }

    [Fact]
    public void DefectWithoutLimitIsStillReportedWithNullLimit()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("unnamed-layer.scene.txt"));
        var r = TestSupport.Run(p, null, "{\"USV001\":0,\"USV002\":0,\"USV004\":0}");

        Assert.Equal(1, r.Code);
        Assert.Contains(r.Findings, f => f.Rule == "USV003" && f.LimitKind == JsonValueKind.Null);
    }

    [Fact]
    public void FindingsWithinALimitAreReportedAsInfo()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("unnamed-layer.scene.txt"));
        var r = TestSupport.Run(p, null, "{\"USV001\":0,\"USV002\":0,\"USV003\":1,\"USV004\":0}");

        Assert.Equal(0, r.Code);
        var f = Assert.Single(r.Findings, x => x.Rule == "USV003");
        Assert.Equal("info", f.Severity);
        Assert.Equal("1 finding(s) of USV003 within the limit of 1", f.Message);
    }

    [Fact]
    public void BinarySceneGivesSceneFormatErrorFinding()
    {
        using var p = TestSupport.NewProject("UnityFS\0\0\0\0\0\0\0\0\0\0");
        var r = TestSupport.Run(p);

        Assert.Equal(1, r.Code);
        var f = Assert.Single(r.Findings, x => x.Rule == "scene-format");
        Assert.Equal("the scene is not in text format; use Force Text", f.Message);
    }

    [Fact]
    public void SceneArgumentsReplaceDiscoveryAndKeepPathsRelativeWhenInsideTheProject()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("unnamed-layer.scene.txt"));
        string other = p.Write("Other/x.unity", TestSupport.ReadFixture("correct.scene.txt"));
        var extra = new List<string> { "--scene", other, "--scene", other };
        var r = TestSupport.Run(p, extra);

        Assert.Equal(0, r.Code);
        Assert.Equal("Other/x.unity", Assert.Single(r.InputPaths));
    }

    [Fact]
    public void SceneOutsideTheProjectIsReportedByFileNameWithoutTheLocalFolder()
    {
        using var p = TestSupport.NewProject("x");
        using var outside = new TestProject();
        string scene = outside.Write("s.unity", TestSupport.ReadFixture("correct.scene.txt"));
        var r = TestSupport.Run(p, new List<string> { "--scene", scene });

        Assert.Equal("s.unity", Assert.Single(r.InputPaths));
    }

    [Theory]
    [InlineData("")]
    [InlineData("--bogus")]
    [InlineData("--project")]
    [InlineData("--project|x")]
    [InlineData("--project|x|--limits|y")]
    [InlineData("--project|--limits|--json|r.json")]
    [InlineData("--project|x|--limits|--json|r.json")]
    public void UsageErrorsExitTwo(string joined)
    {
        using var so = new StringWriter();
        using var se = new StringWriter();
        int code = ToolRunner.Run(joined.Split('|'), so, se, () => TestSupport.FixedNow);

        Assert.Equal(2, code);
        Assert.Contains("usage:", se.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void MissingProjectFolderLimitsFileAndSceneExitTwo()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        string limits = p.Write("limits.json", TestSupport.AllLimits);
        string json = Path.Combine(p.Root, "r.json");
        string nowhere = Path.Combine(p.Root, "nowhere");

        Assert.Equal(2, Exec("--project", nowhere, "--limits", limits, "--json", json));
        Assert.Equal(2, Exec("--project", p.Root, "--limits", nowhere, "--json", json));
        Assert.Equal(2, Exec("--project", p.Root, "--limits", limits, "--json", json, "--scene", nowhere));
        Assert.False(File.Exists(json));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"USV001\":-1}")]
    [InlineData("{\"USV001\":\"x\"}")]
    [InlineData("{\"USV001\":1.5}")]
    public void InvalidLimitsFileExitsTwoAndNeverPasses(string limits)
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        var r = TestSupport.Run(p, null, limits);

        Assert.Equal(2, r.Code);
    }

    [Fact]
    public void OversizedLimitsFileExitsTwo()
    {
        using var p = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        var r = TestSupport.Run(p, null, "{\"a\":\"" + new string('x', 1024 * 1024) + "\"}");

        Assert.Equal(2, r.Code);
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        using var so = new StringWriter();
        Assert.ThrowsAny<ArgumentException>(() => ToolRunner.Run(null!, so, so, () => TestSupport.FixedNow));
        Assert.ThrowsAny<ArgumentException>(() => ToolRunner.Run(new List<string>(), null!, so, () => TestSupport.FixedNow));
        Assert.ThrowsAny<ArgumentException>(() => ToolRunner.Run(new List<string>(), so, null!, () => TestSupport.FixedNow));
        Assert.ThrowsAny<ArgumentException>(() => ToolRunner.Run(new List<string>(), so, so, null!));
    }

    private static int Exec(params string[] args)
    {
        using var so = new StringWriter();
        using var se = new StringWriter();
        return ToolRunner.Run(args, so, se, () => TestSupport.FixedNow);
    }
}
