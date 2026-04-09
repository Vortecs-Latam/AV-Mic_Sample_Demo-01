namespace Mic_Sample_Demo_01.Services.Backend.Models;

public sealed class BackendEventItem
{
    public string Label { get; init; } = "Unknown";
    public double? Confidence { get; init; }
    public double? StartSeconds { get; init; }
    public double? EndSeconds { get; init; }
    public string? SourcePath { get; init; }

    public string TimingText
    {
        get
        {
            if (StartSeconds is null && EndSeconds is null)
                return "Timing unavailable";

            if (StartSeconds is not null && EndSeconds is not null)
                return $"{StartSeconds.Value:0.00}s → {EndSeconds.Value:0.00}s";

            if (StartSeconds is not null)
                return $"{StartSeconds.Value:0.00}s";

            return $"Until {EndSeconds!.Value:0.00}s";
        }
    }

    public string ConfidenceText => Confidence is null
        ? "Confidence unavailable"
        : $"Confidence {(Confidence.Value * 100d):0.0}%";
}