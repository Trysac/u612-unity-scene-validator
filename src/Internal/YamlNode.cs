namespace Trysac.UnitySceneValidator.Internal;

internal abstract class YamlNode { }

internal sealed class YamlScalar : YamlNode
{
    public string Value { get; }

    public YamlScalar(string value)
    {
        Value = value;
    }

    public long AsLong() => long.Parse(Value, System.Globalization.CultureInfo.InvariantCulture);

    public int AsInt() => int.Parse(Value, System.Globalization.CultureInfo.InvariantCulture);
}

internal sealed class YamlMapping : YamlNode
{
    public Dictionary<string, YamlNode> Children { get; } = new();
}

internal sealed class YamlSequence : YamlNode
{
    public List<YamlNode> Items { get; } = new();
}
