using Mic_Sample_Demo_01.Controls;
using Mic_Sample_Demo_01.Services.Backend;
using Mic_Sample_Demo_01.Services.Backend.Models;

namespace Mic_Sample_Demo_01.Pages.Services;

public static class BackendResponsePresenter
{
    public static BackendResponsePresentation Parse(string? responsePayload)
    {
        if (string.IsNullOrWhiteSpace(responsePayload))
        {
            return new BackendResponsePresentation
            {
                Summary = "Backend returned an empty response payload.",
                Events = Array.Empty<BackendEventRow>(),
                RawPreview = string.Empty,
                ParsedEventCount = 0,
                HighlightedEventCount = 0,
                TopClass = string.Empty
            };
        }

        var summary = InferenceResponseParser.Parse(responsePayload);
        var rows = summary.Events
    .Select(static item => BuildRow(item))
    .Where(static row => row is not null)
    .Cast<BackendEventRow>()
    .ToArray();

        int highlightedCount = rows.Count(static row => row.IsHighConfidence);
        string title = string.IsNullOrWhiteSpace(summary.Title) ? "No classification detected" : summary.Title;
        string subtitle = string.IsNullOrWhiteSpace(summary.Subtitle) ? "Backend response parsed." : summary.Subtitle;

        return new BackendResponsePresentation
        {
            Summary = $"Top class: {title} • High-confidence events: {highlightedCount} • Parsed events: {rows.Length}",
            Events = rows,
            RawPreview = summary.RawJson,
            ParsedEventCount = rows.Length,
            HighlightedEventCount = highlightedCount,
            TopClass = title,
            Subtitle = subtitle
        };
    }

    private static BackendEventRow? BuildRow(BackendEventItem item)
    {
        if (item is null)
            return null;

        double? confidence = item.Confidence;
        bool isHighConfidence = confidence is not null && confidence.Value >= 0.70d;

        return new BackendEventRow
        {
            Title = string.IsNullOrWhiteSpace(item.Label) ? "Unnamed event" : item.Label,
            TimeText = BuildCompactTimeText(item),
            ConfidenceText = confidence is null ? "-" : $"{confidence.Value * 100d:0.0}%",
            Confidence = confidence,
            StartSeconds = item.StartSeconds,
            EndSeconds = item.EndSeconds,
            IsHighConfidence = isHighConfidence,
            SourcePath = item.SourcePath ?? string.Empty
        };
    }

    private static string BuildCompactTimeText(BackendEventItem item)
    {
        if (item.StartSeconds is not null)
            return $"{item.StartSeconds.Value:0.0}s";

        if (item.EndSeconds is not null)
            return $"{item.EndSeconds.Value:0.0}s";

        return "-";
    }
}

public sealed class BackendResponsePresentation
{
    public string Summary { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string TopClass { get; init; } = string.Empty;
    public int ParsedEventCount { get; init; }
    public int HighlightedEventCount { get; init; }
    public IReadOnlyList<BackendEventRow> Events { get; init; } = Array.Empty<BackendEventRow>();
    public string RawPreview { get; init; } = string.Empty;
}
