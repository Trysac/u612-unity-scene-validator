using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trysac.UnitySceneValidator;

/// <summary>Writes a <see cref="ToolReport"/> as tool-report.v1 JSON.</summary>
public static class ToolReportJson
{
    private static readonly Regex Sha = new(@"\A[a-f0-9]{64}\z", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly HashSet<string> Verdicts = new(StringComparer.Ordinal) { "pass", "fail", "advisory", "not_measured" };
    private static readonly HashSet<string> Severities = new(StringComparer.Ordinal) { "info", "warning", "error" };

    /// <summary>Serializes the report. Text is cut to the schema maximums and line breaks become spaces.</summary>
    /// <param name="report">The report.</param>
    /// <returns>The JSON text.</returns>
    /// <exception cref="ArgumentException">A field is empty, a verdict, severity or hash is invalid, or a value type is unsupported.</exception>
    public static string Serialize(ToolReport report)
    {
        Guard.NotNull(report, nameof(report));
        if (!Verdicts.Contains(report.Verdict))
        {
            throw new ArgumentException("invalid verdict");
        }

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("tool", Required(report.Tool, 120, "tool"));
            w.WriteString("tool_version", Required(report.ToolVersion, 60, "tool_version"));
            w.WriteString("date", report.Date.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            w.WriteStartArray("inputs");
            foreach (var input in report.Inputs)
            {
                CheckSha(input.Sha256);
                w.WriteStartObject();
                w.WriteString("path", Required(input.Path, 300, "path"));
                w.WriteString("sha256", input.Sha256);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            CheckSha(report.ConfigSha256);
            w.WriteString("config_sha256", report.ConfigSha256);
            w.WriteString("verdict", report.Verdict);
            w.WriteStartArray("findings");
            foreach (var f in report.Findings)
            {
                if (!Severities.Contains(f.Severity))
                {
                    throw new ArgumentException("invalid severity");
                }

                w.WriteStartObject();
                w.WriteString("rule", Required(f.Rule, 120, "rule"));
                w.WriteString("severity", f.Severity);
                w.WriteString("subject", Required(f.Subject, 300, "subject"));
                WriteValue(w, "value", f.Value);
                WriteValue(w, "limit", f.Limit);
                w.WriteString("message", Required(f.Message, 300, "message"));
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteString("summary", Required(report.Summary, 200, "summary"));
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    internal static string Clip(string value, int max)
    {
        string flat = value.Replace('\r', ' ').Replace('\n', ' ');
        return flat.Length > max ? flat.Substring(0, max) : flat;
    }

    private static string Required(string value, int max, string name)
    {
        string clipped = Clip(value, max);
        if (clipped.Trim().Length == 0)
        {
            throw new ArgumentException(name + " must not be empty");
        }

        return clipped;
    }

    private static void CheckSha(string sha)
    {
        if (!Sha.IsMatch(sha))
        {
            throw new ArgumentException("sha256 must be 64 lowercase hex characters");
        }
    }

    private static void WriteValue(Utf8JsonWriter w, string name, object? value)
    {
        switch (value)
        {
            case null:
                w.WriteNull(name);
                break;
            case string s:
                w.WriteString(name, Clip(s, 300));
                break;
            case bool b:
                w.WriteBoolean(name, b);
                break;
            case int i:
                w.WriteNumber(name, i);
                break;
            case long l:
                w.WriteNumber(name, l);
                break;
            case double d:
                w.WriteNumber(name, d);
                break;
            default:
                throw new ArgumentException("unsupported finding value type");
        }
    }
}
