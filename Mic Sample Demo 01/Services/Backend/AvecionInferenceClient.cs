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

        Report($"POST {endpoint}");

        using var response = await _http.PostAsJsonAsync(inferUri, request, cancellationToken: ct);
        string body = await response.Content.ReadAsStringAsync(ct);
        Report($"POST /infer -> {(int)response.StatusCode} {response.ReasonPhrase}");

        _log.LogInformation("Final infer URI: {InferUri}", inferUri.ToString());
        _log.LogInformation(
            "Inference response status {StatusCode}. Body length={BodyLength}",
            (int)response.StatusCode,
            body?.Length ?? 0);

        response.EnsureSuccessStatusCode();

        Report($"Infer response length={body?.Length ?? 0}");
        return body;
    }
}