namespace Trysac.UnitySceneValidator;

/// <summary>An input file of a report: its path and SHA-256.</summary>
public sealed class ReportInput
{
    /// <summary>Creates an input entry.</summary>
    /// <param name="path">The path.</param>
    /// <param name="sha256">Lowercase hex SHA-256 of the file.</param>
    public ReportInput(string path, string sha256)
    {
        Guard.NotNullOrEmpty(path, nameof(path));
        Guard.NotNullOrEmpty(sha256, nameof(sha256));
        Path = path;
        Sha256 = sha256;
    }

    /// <summary>The path.</summary>
    public string Path { get; }

    /// <summary>Lowercase hex SHA-256.</summary>
    public string Sha256 { get; }
}

/// <summary>A finding of a tool-report.v1 report.</summary>
public sealed class ReportFinding
{
    /// <summary>Severity info.</summary>
    public const string Info = "info";

    /// <summary>Severity warning.</summary>
    public const string Warning = "warning";

    /// <summary>Severity error.</summary>
    public const string Error = "error";

    /// <summary>Creates a finding.</summary>
    /// <param name="rule">Rule id.</param>
    /// <param name="severity">info, warning or error.</param>
    /// <param name="subject">What the finding is about.</param>
    /// <param name="value">Measured value: null, string, bool, int, long or double.</param>
    /// <param name="limit">Limit, same types as the value.</param>
    /// <param name="message">Readable message.</param>
    public ReportFinding(string rule, string severity, string subject, object? value, object? limit, string message)
    {
        Guard.NotNull(rule, nameof(rule));
        Guard.NotNull(severity, nameof(severity));
        Guard.NotNull(subject, nameof(subject));
        Guard.NotNull(message, nameof(message));
        Rule = rule;
        Severity = severity;
        Subject = subject;
        Value = value;
        Limit = limit;
        Message = message;
    }

    /// <summary>Rule id.</summary>
    public string Rule { get; }

    /// <summary>Severity.</summary>
    public string Severity { get; }

    /// <summary>Subject.</summary>
    public string Subject { get; }

    /// <summary>Measured value; null when it was not measured.</summary>
    public object? Value { get; }

    /// <summary>Limit; null when there is none.</summary>
    public object? Limit { get; }

    /// <summary>Message.</summary>
    public string Message { get; }
}

/// <summary>A tool-report.v1 report.</summary>
public sealed class ToolReport
{
    /// <summary>Verdict pass.</summary>
    public const string Pass = "pass";

    /// <summary>Verdict fail.</summary>
    public const string Fail = "fail";

    /// <summary>Verdict advisory.</summary>
    public const string Advisory = "advisory";

    /// <summary>Verdict not_measured.</summary>
    public const string NotMeasured = "not_measured";

    /// <summary>Creates a report.</summary>
    /// <param name="tool">Tool name.</param>
    /// <param name="toolVersion">Tool version.</param>
    /// <param name="date">Report date.</param>
    /// <param name="inputs">Input files.</param>
    /// <param name="configSha256">SHA-256 of the limits file.</param>
    /// <param name="verdict">One of the verdict constants.</param>
    /// <param name="findings">Findings.</param>
    /// <param name="summary">One-line summary.</param>
    public ToolReport(
        string tool,
        string toolVersion,
        DateTimeOffset date,
        IReadOnlyList<ReportInput> inputs,
        string configSha256,
        string verdict,
        IReadOnlyList<ReportFinding> findings,
        string summary)
    {
        Guard.NotNull(tool, nameof(tool));
        Guard.NotNull(toolVersion, nameof(toolVersion));
        Guard.NotNull(inputs, nameof(inputs));
        Guard.NotNull(configSha256, nameof(configSha256));
        Guard.NotNull(verdict, nameof(verdict));
        Guard.NotNull(findings, nameof(findings));
        Guard.NotNull(summary, nameof(summary));
        Tool = tool;
        ToolVersion = toolVersion;
        Date = date;
        Inputs = inputs;
        ConfigSha256 = configSha256;
        Verdict = verdict;
        Findings = findings;
        Summary = summary;
    }

    /// <summary>Tool name.</summary>
    public string Tool { get; }

    /// <summary>Tool version.</summary>
    public string ToolVersion { get; }

    /// <summary>Report date.</summary>
    public DateTimeOffset Date { get; }

    /// <summary>Input files.</summary>
    public IReadOnlyList<ReportInput> Inputs { get; }

    /// <summary>SHA-256 of the limits file.</summary>
    public string ConfigSha256 { get; }

    /// <summary>Verdict.</summary>
    public string Verdict { get; }

    /// <summary>Findings.</summary>
    public IReadOnlyList<ReportFinding> Findings { get; }

    /// <summary>One-line summary.</summary>
    public string Summary { get; }
}
