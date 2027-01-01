using System.Diagnostics;
using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class CommandProcessTests
{
    [Fact]
    public async Task CommandRunsAsSeparateProcessWithExitCodesAndOutput()
    {
        using var good = TestSupport.NewProject(TestSupport.ReadFixture("correct.scene.txt"));
        var ok = await RunCommand(good);
        Assert.Equal(0, ok.Code);
        Assert.Contains("verdict pass", ok.Out, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(good.Root, "out", "report.json")));

        using var bad = TestSupport.NewProject(TestSupport.ReadFixture("rigidbody-no-collider.scene.txt"));
        var fail = await RunCommand(bad);
        Assert.Equal(1, fail.Code);
        Assert.Contains("USV004", fail.Out, StringComparison.Ordinal);
    }

    private static async Task<RunResult> RunCommand(TestProject p)
    {
        string limits = p.Write("limits.json", TestSupport.AllLimits);
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = TestSupport.RepoRoot(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var a in new List<string> { "run", "--project", "cli/Cli.csproj", "--", "--project", p.Root, "--limits", limits, "--json", Path.Combine(p.Root, "out", "report.json") })
        {
            info.ArgumentList.Add(a);
        }

        using var process = Process.Start(info)!;
        var outTask = process.StandardOutput.ReadToEndAsync();
        var errTask = process.StandardError.ReadToEndAsync();
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        await process.WaitForExitAsync(cts.Token);
        return new RunResult { Code = process.ExitCode, Out = await outTask, Err = await errTask };
    }
}
