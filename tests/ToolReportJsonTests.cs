using System.Text.Json;
using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

public sealed class ToolReportJsonTests
{
    private static readonly string Sha = new('a', 64);
    private static readonly IReadOnlyList<ReportInput> NoInputs = new List<ReportInput>();

    private static ToolReport Make(string verdict, IReadOnlyList<ReportFinding> findings, string summary = "ok", string sha = "")
    {
        return new ToolReport("tool", "1.0", TestSupport.FixedNow, NoInputs, sha.Length == 0 ? Sha : sha, verdict, findings, summary);
    }

    [Fact]
    public void SerializeWritesEveryValueTypeAndValidatesAgainstTheSchema()
    {
        var findings = new List<ReportFinding>
        {
            new("r1", "error", "s", 3L, 0, "m"),
            new("r2", "warning", "s", "text", true, "m"),
            new("r3", "info", "s", 1.5, null, "m"),
            new("r4", "info", "s", null, false, "m"),
        };
        string json = ToolReportJson.Serialize(Make("advisory", findings));

        Assert.Empty(SchemaCheck.Errors(json));
        using var doc = JsonDocument.Parse(json);
        var arr = doc.RootElement.GetProperty("findings");
        Assert.Equal(3, arr[0].GetProperty("value").GetInt32());
        Assert.Equal(JsonValueKind.True, arr[1].GetProperty("limit").ValueKind);
        Assert.Equal(1.5, arr[2].GetProperty("value").GetDouble());
        Assert.Equal(JsonValueKind.Null, arr[3].GetProperty("value").ValueKind);
    }

    [Fact]
    public void SerializeClipsLongTextAndFlattensLineBreaks()
    {
        var findings = new List<ReportFinding> { new("r", "info", "s", null, null, new string('x', 500)) };
        string json = ToolReportJson.Serialize(Make("pass", findings, "a\nb"));

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(300, doc.RootElement.GetProperty("findings")[0].GetProperty("message").GetString()!.Length);
        Assert.Equal("a b", doc.RootElement.GetProperty("summary").GetString());
        Assert.Empty(SchemaCheck.Errors(json));
    }

    [Fact]
    public void SerializeWritesInputs()
    {
        var inputs = new List<ReportInput> { new("Assets/a.unity", Sha) };
        var report = new ToolReport("tool", "1.0", TestSupport.FixedNow, inputs, Sha, "pass", new List<ReportFinding>(), "ok");

        Assert.Empty(SchemaCheck.Errors(ToolReportJson.Serialize(report)));
    }

    [Fact]
    public void SerializeRejectsInvalidVerdictSeverityShaAndEmptyFields()
    {
        var none = new List<ReportFinding>();
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(Make("ok", none)));
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(Make("pass", none, sha: "ABC")));
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(Make("pass", none, summary: "\n")));
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(Make("pass", new List<ReportFinding> { new("r", "fatal", "s", null, null, "m") })));
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(Make("pass", new List<ReportFinding> { new("", "info", "s", null, null, "m") })));
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(Make("pass", new List<ReportFinding> { new("r", "info", "s", new object(), null, "m") })));
        var badInput = new ToolReport("tool", "1.0", TestSupport.FixedNow, new List<ReportInput> { new("p", "zz") }, Sha, "pass", none, "ok");
        Assert.Throws<ArgumentException>(() => ToolReportJson.Serialize(badInput));
    }

    [Fact]
    public void SerializeRejectsNull()
    {
        Assert.ThrowsAny<ArgumentException>(() => ToolReportJson.Serialize(null!));
    }
}
