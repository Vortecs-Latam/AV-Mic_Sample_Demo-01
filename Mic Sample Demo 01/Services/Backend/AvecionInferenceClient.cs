using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class AvecionInferenceClient : IAvecionInferenceClient
{
    private readonly HttpClient _http;
    private readonly ILogger<AvecionInferenceClient> _log;

    public AvecionInferenceClient(HttpClient http, ILogger<AvecionInferenceClient> log)
    {
        _http = http;
        _log = log;
    }
    
    public async Task<string> InferAsync(string endpoint, YAMNetInferRequest request, Action<string>? report = null, CancellationToken ct = default)
    {
        void Report(string message)
        {
            _log.LogInformation(message);
            report?.Invoke(message);
        }

        if (string.IsNullOrWhiteSpace(endpoint))
            throw new ArgumentException("Endpoint is required.", nameof(endpoint));

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var inferUri))
            throw new InvalidOperationException($"Infer endpoint is not absolute: {endpoint}");

        string[] segments = inferUri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        string slotText = segments.Length >= 2 ? segments[1] : "?";

        Report($"POST /infer [slot={slotText}] -> {endpoint}");

        using var response = await _http.PostAsJsonAsync(inferUri, request, cancellationToken: ct);
        string body = await response.Content.ReadAsStringAsync(ct);

        Report($"POST /infer [slot={slotText}] -> {(int)response.StatusCode} {response.ReasonPhrase}");

        _log.LogInformation("Final infer URI: {InferUri}", inferUri.ToString());
        _log.LogInformation(
            "Inference response status {StatusCode}. Body length={BodyLength}",
            (int)response.StatusCode,
            body?.Length ?? 0);

        response.EnsureSuccessStatusCode();

        Report($"Infer response length={body?.Length ?? 0}");
        Report($"Infer response payload captured");

        try
        {
            using var doc = JsonDocument.Parse(body);

            string? classification = null;

            if (doc.RootElement.TryGetProperty("label", out var labelEl) &&
                labelEl.ValueKind == JsonValueKind.String)
            {
                classification = labelEl.GetString();
            }
            else if (doc.RootElement.TryGetProperty("class_name", out var classNameEl) &&
                     classNameEl.ValueKind == JsonValueKind.String)
            {
                classification = classNameEl.GetString();
            }
            else if (doc.RootElement.TryGetProperty("top_class", out var topClassEl) &&
                     topClassEl.ValueKind == JsonValueKind.String)
            {
                classification = topClassEl.GetString();
            }

            if (!string.IsNullOrWhiteSpace(classification))
                Report($"Classification: {classification}");
            else
                Report("Classification: <not found in response body>");
        }
        catch (Exception ex)
        {
            Report($"Classification parse error: {ex.Message}");
        }

        return body;
    }
}