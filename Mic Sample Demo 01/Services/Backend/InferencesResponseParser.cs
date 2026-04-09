using System.Text.Json;
using Mic_Sample_Demo_01.Services.Backend.Models;

namespace Mic_Sample_Demo_01.Services.Backend;

public static class InferenceResponseParser
{
    private static readonly string[] EventArrayNames =
    [
        "detected_events",
        "events",
        "predictions",
        "segments",
        "results",
        "detections",
        "items"
    ];

    public static BackendInferenceSummary Parse(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return new BackendInferenceSummary
            {
                Title = "No response payload",
                Subtitle = "Backend returned an empty body.",
                RawJson = string.Empty
            };
        }

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var events = new List<BackendEventItem>();
            ExtractEvents(doc.RootElement, "$", events);

            string? title = FindFirstString(doc.RootElement, "label", "class_name", "top_class", "event", "name");
            if (string.IsNullOrWhiteSpace(title) && events.Count > 0)
                title = events[0].Label;

            string subtitle = events.Count > 0
                ? $"{events.Count} event(s) parsed from backend response."
                : "No event list found in response; showing best classification only.";

            return new BackendInferenceSummary
            {
                Title = string.IsNullOrWhiteSpace(title) ? "No classification detected" : title,
                Subtitle = subtitle,
                Events = events
                    .OrderBy(e => e.StartSeconds ?? double.MaxValue)
                    .ThenByDescending(e => e.Confidence ?? double.MinValue)
                    .ToArray(),
                RawJson = PrettyPrint(rawJson)
            };
        }
        catch (Exception ex)
        {
            return new BackendInferenceSummary
            {
                Title = "Response parse failed",
                Subtitle = ex.Message,
                RawJson = rawJson
            };
        }
    }

    private static void ExtractEvents(JsonElement element, string path, List<BackendEventItem> events)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                {
                    foreach (string arrayName in EventArrayNames)
                    {
                        if (TryGetProperty(element, arrayName, out var eventArray) && eventArray.ValueKind == JsonValueKind.Array)
                        {
                            int index = 0;
                            foreach (var item in eventArray.EnumerateArray())
                            {
                                if (TryBuildEvent(item, $"{path}.{arrayName}[{index}]", out var parsed))
                                    events.Add(parsed);

                                ExtractEvents(item, $"{path}.{arrayName}[{index}]", events);
                                index++;
                            }
                        }
                    }

                    foreach (var property in element.EnumerateObject())
                        ExtractEvents(property.Value, $"{path}.{property.Name}", events);
                    break;
                }
            case JsonValueKind.Array:
                {
                    int index = 0;
                    foreach (var item in element.EnumerateArray())
                    {
                        ExtractEvents(item, $"{path}[{index}]", events);
                        index++;
                    }
                    break;
                }
        }
    }

    private static bool TryBuildEvent(JsonElement element, string path, out BackendEventItem result)
    {
        result = default!;

        if (element.ValueKind != JsonValueKind.Object)
            return false;

        string? label = FindFirstString(element,
            "label", "class_name", "top_class", "event_name", "event", "name", "class", "category");

        double? confidence = FindFirstNumber(element,
            "confidence", "score", "probability", "confidence_score", "value");

        double? start = FindFirstNumber(element,
            "start", "start_s", "start_sec", "start_time", "begin", "onset", "time", "timestamp");

        double? end = FindFirstNumber(element,
            "end", "end_s", "end_sec", "end_time", "stop", "offset");

        if (string.IsNullOrWhiteSpace(label) && confidence is null && start is null && end is null)
            return false;

        if (confidence is > 1.0001d)
            confidence /= 100d;

        result = new BackendEventItem
        {
            Label = string.IsNullOrWhiteSpace(label) ? "Unnamed event" : label,
            Confidence = confidence,
            StartSeconds = start,
            EndSeconds = end,
            SourcePath = path
        };

        return true;
    }

    private static bool TryGetProperty(JsonElement element, string propertyName, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? FindFirstString(JsonElement element, params string[] propertyNames)
    {
        foreach (string propertyName in propertyNames)
        {
            if (TryGetProperty(element, propertyName, out var value) && value.ValueKind == JsonValueKind.String)
                return value.GetString();
        }

        return null;
    }

    private static double? FindFirstNumber(JsonElement element, params string[] propertyNames)
    {
        foreach (string propertyName in propertyNames)
        {
            if (!TryGetProperty(element, propertyName, out var value))
                continue;

            if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number))
                return number;

            if (value.ValueKind == JsonValueKind.String && double.TryParse(value.GetString(), out number))
                return number;
        }

        return null;
    }

    private static string PrettyPrint(string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        return JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true });
    }
}