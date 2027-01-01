using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Trysac.UnitySceneValidator.Tests;

internal static class SchemaCheck
{
    public static IReadOnlyList<string> Errors(string json)
    {
        using var schema = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestSupport.RepoRoot(), "schemas", "c5-tool-report.v1.schema.json")));
        using var doc = JsonDocument.Parse(json);
        var errors = new List<string>();
        Check(schema.RootElement, doc.RootElement, "$", errors);
        return errors;
    }

    private static bool TypeOk(string type, JsonElement v)
    {
        return type switch
        {
            "string" => v.ValueKind == JsonValueKind.String,
            "number" => v.ValueKind == JsonValueKind.Number,
            "boolean" => v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False,
            "null" => v.ValueKind == JsonValueKind.Null,
            "object" => v.ValueKind == JsonValueKind.Object,
            "array" => v.ValueKind == JsonValueKind.Array,
            _ => false,
        };
    }

    private static void Check(JsonElement s, JsonElement v, string at, List<string> errors)
    {
        if (s.TryGetProperty("type", out var t))
        {
            var types = t.ValueKind == JsonValueKind.Array
                ? t.EnumerateArray().Select(x => x.GetString()!).ToList()
                : new List<string> { t.GetString()! };
            if (!types.Any(x => TypeOk(x, v)))
            {
                errors.Add(at + ": wrong type");
                return;
            }
        }

        if (s.TryGetProperty("enum", out var e) && !(v.ValueKind == JsonValueKind.String && e.EnumerateArray().Any(x => x.GetString() == v.GetString())))
        {
            errors.Add(at + ": not in enum");
        }

        if (v.ValueKind == JsonValueKind.String)
        {
            string str = v.GetString()!;
            if (s.TryGetProperty("minLength", out var min) && str.Length < min.GetInt32())
            {
                errors.Add(at + ": too short");
            }

            if (s.TryGetProperty("maxLength", out var max) && str.Length > max.GetInt32())
            {
                errors.Add(at + ": too long");
            }

            if (s.TryGetProperty("pattern", out var pattern) && !Regex.IsMatch(str, pattern.GetString()!))
            {
                errors.Add(at + ": pattern");
            }

            if (s.TryGetProperty("format", out var fmt) && fmt.GetString() == "date-time"
                && !DateTimeOffset.TryParse(str, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
            {
                errors.Add(at + ": date-time");
            }
        }

        if (v.ValueKind == JsonValueKind.Object)
        {
            if (s.TryGetProperty("required", out var req))
            {
                foreach (var name in req.EnumerateArray())
                {
                    if (!v.TryGetProperty(name.GetString()!, out _))
                    {
                        errors.Add(at + ": missing " + name.GetString());
                    }
                }
            }

            bool hasProps = s.TryGetProperty("properties", out var props);
            foreach (var prop in v.EnumerateObject())
            {
                if (hasProps && props.TryGetProperty(prop.Name, out var sub))
                {
                    Check(sub, prop.Value, at + "." + prop.Name, errors);
                }
                else if (s.TryGetProperty("additionalProperties", out var ap) && ap.ValueKind == JsonValueKind.False)
                {
                    errors.Add(at + ": extra key " + prop.Name);
                }
            }
        }

        if (v.ValueKind == JsonValueKind.Array && s.TryGetProperty("items", out var items))
        {
            int i = 0;
            foreach (var item in v.EnumerateArray())
            {
                Check(items, item, at + "[" + i + "]", errors);
                i++;
            }
        }
    }
}

public sealed class SchemaTests
{
    private const string Valid = "{\"tool\":\"t\",\"tool_version\":\"1\",\"date\":\"2025-01-02T03:04:05Z\",\"inputs\":[],\"config_sha256\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\",\"verdict\":\"pass\",\"findings\":[],\"summary\":\"ok\"}";

    private static readonly string[] RequiredKeys = { "tool", "tool_version", "date", "inputs", "config_sha256", "verdict", "findings", "summary" };

    [Fact]
    public void SchemaFileDeclaresTheC5Contract()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestSupport.RepoRoot(), "schemas", "c5-tool-report.v1.schema.json")));
        Assert.Equal("tool-report.v1", doc.RootElement.GetProperty("title").GetString());
        Assert.Equal(RequiredKeys, doc.RootElement.GetProperty("required").EnumerateArray().Select(x => x.GetString()).ToArray());
        Assert.Equal(JsonValueKind.False, doc.RootElement.GetProperty("additionalProperties").ValueKind);
    }

    [Fact]
    public void ValidDocumentHasNoErrors()
    {
        Assert.Empty(SchemaCheck.Errors(Valid));
    }

    [Theory]
    [InlineData("\"verdict\":\"pass\"", "\"verdict\":\"ok\"")]
    [InlineData("\"tool\":\"t\"", "\"tool\":\"t\",\"extra\":1")]
    [InlineData("\"summary\":\"ok\"", "\"summary\":\"a\\nb\"")]
    [InlineData("\"tool\":\"t\",", "")]
    [InlineData("\"inputs\":[]", "\"inputs\":[{\"path\":\"p\",\"sha256\":\"zz\"}]")]
    public void InvalidDocumentsAreRejected(string from, string to)
    {
        Assert.NotEmpty(SchemaCheck.Errors(Valid.Replace(from, to, StringComparison.Ordinal)));
    }
}
