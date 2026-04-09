namespace Mic_Sample_Demo_01.Services.Backend.Models;

public sealed class BackendInferenceSummary
{
    public string Title { get; init; } = "No classification detected";
    public string Subtitle { get; init; } = "Raw payload available below.";
    public IReadOnlyList<BackendEventItem> Events { get; init; } = Array.Empty<BackendEventItem>();
    public string RawJson { get; init; } = string.Empty;
}