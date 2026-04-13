namespace Mic_Sample_Demo_01.Controls;

public sealed class BackendEventRow
{
    public string Title { get; init; } = "-";
    public string TimeText { get; init; } = "-";
    public string ConfidenceText { get; init; } = "-";
    public double? Confidence { get; init; }
    public double? StartSeconds { get; init; }
    public double? EndSeconds { get; init; }
    public bool IsHighConfidence { get; init; }
    public string SourcePath { get; init; } = string.Empty;
}
