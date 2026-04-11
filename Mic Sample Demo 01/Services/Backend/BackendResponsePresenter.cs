using Mic_Sample_Demo_01.Controls;
using System.Text.Json;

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
                RawPreview = string.Empty
            };
        }

        try
        {
            using var doc = JsonDocument.Parse(responsePayload);
            JsonElement root = doc.RootElement;

            string? topClass = TryGetFirstString(
                root,
                "label",
                "class_name",
                "top_class",
                "class",
                "prediction",
                "predicted_class",
                "detected_class");

            List<BackendEventRow> rows = ExtractRows(root);

            string summary;
            if (!string.IsNullOrWhiteSpace(topClass) && rows.Count > 0)
            {
                summary = $"Top class: {topClass} • Parsed events: {rows.Count}";
            }
            else if (!string.IsNullOrWhiteSpace(topClass))
            {
                summary = $"Top class: {topClass}";
            }
            else if (rows.Count > 0)
            {
                summary = $"Parsed events: {rows.Count}";
            }
            else
            {
                summary = "Response captured, but no event list could be confidently parsed.";
            }

            return new BackendResponsePresentation
            {
                Summary = summary,
                Events = rows,
                RawPreview = BuildRawPreview(root)
            };
        }
        catch (Exception ex)
        {
            return new BackendResponsePresentation
            {
                Summary = $"Response parse error: {ex.Message}",
                Events = Array.Empty<BackendEventRow>(),
                RawPreview = responsePayload.Length <= 600
                    ? responsePayload
                    : responsePayload[..600] + " ..."
            };
        }
    }

    private static List<BackendEventRow> ExtractRows(JsonElement root)
    {
        var rows = new List<BackendEventRow>();

        foreach (string candidateArrayName in new[]
        {
            "events",
            "detected_events",
            "predictions",
            "segments",
            "results",
            "classes",
            "items"
        })
        {
            if (root.TryGetProperty(candidateArrayName, out JsonElement arrayEl) &&
                arrayEl.ValueKind == JsonValueKind.Array)
            {
                AppendRowsFromArray(arrayEl, rows);
                if (rows.Count > 0)
                    return rows;
            }
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            var single = TryBuildRow(root);
            if (single is not null)
                rows.Add(single);
        }

        return rows;
    }

    private static void AppendRowsFromArray(JsonElement arrayEl, List<BackendEventRow> rows)
    {
        foreach (JsonElement item in arrayEl.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                continue;

            var row = TryBuildRow(item);
            if (row is not null)
                rows.Add(row);
        }
    }

    private static BackendEventRow? TryBuildRow(JsonElement obj)
    {
        string? title = TryGetFirstString(
            obj,
            "label",
            "class_name",
            "top_class",
            "event",
            "name",
            "category",
            "class");

        double? start = TryGetFirstNumber(
            obj,
            "start_sec",
            "start",
            "begin",
            "offset_sec",
            "offset",
            "time");

        double? end = TryGetFirstNumber(
            obj,
            "end_sec",
            "end",
            "stop");

        double? confidence = TryGetFirstNumber(
            obj,
            "confidence",
            "score",
            "probability",
            "mean_score");

        if (string.IsNullOrWhiteSpace(title) &&
            start is null &&
            end is null &&
            confidence is null)
        {
            return null;
        }

        return new BackendEventRow
        {
            Title = string.IsNullOrWhiteSpace(title) ? "(unnamed event)" : title,
            TimeText = FormatTimeText(start, end),
            ConfidenceText = FormatConfidenceText(confidence)
        };
    }

    private static string? TryGetFirstString(JsonElement obj, params string[] propertyNames)
    {
        foreach (string name in propertyNames)
        {
            if (obj.TryGetProperty(name, out JsonElement el) &&
                el.ValueKind == JsonValueKind.String)
            {
                string? value = el.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
        }

        return null;
    }

    private static double? TryGetFirstNumber(JsonElement obj, params string[] propertyNames)
    {
        foreach (string name in propertyNames)
        {
            if (!obj.TryGetProperty(name, out JsonElement el))
                continue;

            if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out double numberValue))
                return numberValue;

            if (el.ValueKind == JsonValueKind.String &&
                double.TryParse(el.GetString(), out double parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    private static string FormatTimeText(double? start, double? end)
    {
        if (start is null && end is null)
            return "time: -";

        if (start is not null && end is not null)
            return $"time: {start.Value:F2}s → {end.Value:F2}s";

        if (start is not null)
            return $"time: {start.Value:F2}s";

        return $"time: {end!.Value:F2}s";
    }

    private static string FormatConfidenceText(double? confidence)
    {
        if (confidence is null)
            return "confidence: -";

        double value = confidence.Value;
        if (value <= 1d)
            return $"confidence: {value:P0}";

        return $"confidence: {value:F3}";
    }

    private static string BuildRawPreview(JsonElement root)
    {
        string compact = root.GetRawText();

        if (compact.Length <= 600)
            return compact;

        return compact[..600] + " ...";
    }
}

public sealed class BackendResponsePresentation
{
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<BackendEventRow> Events { get; init; } = Array.Empty<BackendEventRow>();
    public string RawPreview { get; init; } = string.Empty;
}