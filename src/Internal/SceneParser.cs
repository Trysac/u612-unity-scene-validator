using System.Text;
using System.Text.RegularExpressions;

namespace Trysac.UnitySceneValidator.Internal;

internal sealed class SceneParser
{
    private static readonly Regex HeaderRegex = new(@"^---\s+!u!(\d+)\s+&(\d+)(?:\s+stripped)?\s*$", RegexOptions.Compiled);
    private static readonly string[] LineSeparators = { "\r\n", "\n" };

    public List<SceneDocument> Parse(string text)
    {
        if (!text.StartsWith("%YAML 1.1", StringComparison.Ordinal))
        {
            throw new SceneFormatException();
        }

        var lines = text.Split(LineSeparators, StringSplitOptions.None);
        var documents = new List<SceneDocument>();
        int index = 0;

        // skip directives
        while (index < lines.Length && lines[index].StartsWith('%'))
        {
            index++;
        }

        bool sawDocument = false;
        while (index < lines.Length)
        {
            if (string.IsNullOrWhiteSpace(lines[index]))
            {
                index++;
                continue;
            }

            if (!lines[index].StartsWith("---", StringComparison.Ordinal))
            {
                throw new SceneFormatException();
            }

            var headerLine = lines[index];
            var match = HeaderRegex.Match(headerLine);
            if (!match.Success)
            {
                throw new SceneFormatException();
            }

            if (!int.TryParse(match.Groups[1].Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int classId)
                || !long.TryParse(match.Groups[2].Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long anchor))
            {
                throw new SceneFormatException("the scene has an object header with a number out of range");
            }

            bool isStripped = headerLine.Contains("stripped", StringComparison.OrdinalIgnoreCase);

            index++; // move past header

            // collect body lines until next "---" or end
            var bodyLines = new List<string>();
            while (index < lines.Length && !lines[index].StartsWith("---", StringComparison.Ordinal))
            {
                bodyLines.Add(lines[index]);
                index++;
            }

            // parse body: should be a mapping
            var body = ParseBlock(bodyLines.ToArray(), 0, 0) as YamlMapping;
            if (body == null)
            {
                throw new SceneFormatException();
            }

            documents.Add(new SceneDocument(classId, anchor, isStripped, body));
            sawDocument = true;
        }

        if (!sawDocument)
        {
            throw new SceneFormatException();
        }

        return documents;
    }

    private YamlNode ParseBlock(string[] lines, int startIndex, int indent)
    {
        if (startIndex >= lines.Length)
        {
            return null!;
        }

        string firstLine = lines[startIndex];
        if (GetIndent(firstLine) != indent)
        {
            throw new SceneFormatException();
        }

        if (IsSequenceLine(firstLine, indent))
        {
            return ParseSequence(lines, startIndex, indent);
        }
        else if (firstLine.Contains(':'))
        {
            return ParseMapping(lines, startIndex, indent);
        }
        else
        {
            // scalar at this indent? not expected for top-level block
            throw new SceneFormatException();
        }
    }

    private YamlMapping ParseMapping(string[] lines, int startIndex, int indent)
    {
        var mapping = new YamlMapping();
        int i = startIndex;
        while (i < lines.Length && GetIndent(lines[i]) == indent && lines[i].Contains(':') && !IsSequenceLine(lines[i], indent))
        {
            string line = lines[i];
            int colonIndex = line.IndexOf(':');
            string key = line.Substring(0, colonIndex).Trim();
            string valuePart = line.Substring(colonIndex + 1).Trim();
            i++;

            if (valuePart == "")
            {
                // nested value
                if (i < lines.Length && GetIndent(lines[i]) > indent)
                {
                    mapping.Children[key] = ParseBlock(lines, i, GetIndent(lines[i]));
                    // advance i to after the block
                    while (i < lines.Length && GetIndent(lines[i]) > indent)
                    {
                        i++;
                    }
                }
                else if (i < lines.Length && GetIndent(lines[i]) == indent && IsSequenceLine(lines[i], indent))
                {
                    // Unity writes sequences at the same indent as their parent key
                    mapping.Children[key] = ParseSequence(lines, i, indent);
                    while (i < lines.Length && GetIndent(lines[i]) == indent && IsSequenceLine(lines[i], indent))
                    {
                        i++;
                    }
                }
                else
                {
                    mapping.Children[key] = new YamlScalar("");
                }
            }
            else
            {
                mapping.Children[key] = ParseInlineValue(valuePart);
            }
        }
        return mapping;
    }

    private YamlSequence ParseSequence(string[] lines, int startIndex, int indent)
    {
        var sequence = new YamlSequence();
        int i = startIndex;
        while (i < lines.Length && GetIndent(lines[i]) == indent && IsSequenceLine(lines[i], indent))
        {
            string line = lines[i];
            string itemPart = line.Substring(indent + 1).Trim();
            i++;
            if (itemPart == "")
            {
                // nested block
                if (i < lines.Length && GetIndent(lines[i]) > indent)
                {
                    sequence.Items.Add(ParseBlock(lines, i, GetIndent(lines[i])));
                    while (i < lines.Length && GetIndent(lines[i]) > indent)
                    {
                        i++;
                    }
                }
                else
                {
                    sequence.Items.Add(new YamlScalar(""));
                }
            }
            else
            {
                sequence.Items.Add(ParseItemValue(itemPart));
            }
        }
        return sequence;
    }

    private static YamlNode ParseItemValue(string itemPart)
    {
        if (itemPart.StartsWith('{') || itemPart.StartsWith('['))
        {
            return ParseInlineValue(itemPart);
        }

        int colon = itemPart.IndexOf(':');
        if (colon > 0)
        {
            var map = new YamlMapping();
            string key = itemPart.Substring(0, colon).Trim();
            string val = itemPart.Substring(colon + 1).Trim();
            map.Children[key] = val.Length == 0 ? new YamlScalar("") : ParseInlineValue(val);
            return map;
        }

        return new YamlScalar(itemPart);
    }

    private static YamlNode ParseInlineValue(string value)
    {
        if (value.StartsWith('{') && value.EndsWith('}'))
        {
            var map = new YamlMapping();
            string inner = value.Substring(1, value.Length - 2).Trim();
            if (inner.Length > 0)
            {
                foreach (var part in SplitInline(inner))
                {
                    int colon = part.IndexOf(':');
                    if (colon < 0)
                    {
                        continue;
                    }

                    string key = part.Substring(0, colon).Trim();
                    string val = part.Substring(colon + 1).Trim();
                    map.Children[key] = ParseInlineValue(val);
                }
            }
            return map;
        }
        else if (value.StartsWith('[') && value.EndsWith(']'))
        {
            var seq = new YamlSequence();
            string inner = value.Substring(1, value.Length - 2).Trim();
            if (inner.Length > 0)
            {
                foreach (var part in SplitInline(inner))
                {
                    seq.Items.Add(ParseInlineValue(part.Trim()));
                }
            }
            return seq;
        }
        else
        {
            // scalar: could be number, bool, string
            return new YamlScalar(value);
        }
    }

    private static IEnumerable<string> SplitInline(string s)
    {
        int depth = 0;
        var current = new StringBuilder();
        foreach (char c in s)
        {
            if (c == '{' || c == '[')
            {
                depth++;
            }
            else if (c == '}' || c == ']')
            {
                depth--;
            }

            if (c == ',' && depth == 0)
            {
                yield return current.ToString();
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    private static bool IsSequenceLine(string line, int indent)
    {
        return line.Length > indent && line[indent] == '-' && (line.Length == indent + 1 || line[indent + 1] == ' ');
    }

    private static int GetIndent(string line)
    {
        int count = 0;
        while (count < line.Length && line[count] == ' ')
        {
            count++;
        }

        return count;
    }
}

internal sealed record SceneDocument(int ClassId, long Anchor, bool IsStripped, YamlMapping Body);
