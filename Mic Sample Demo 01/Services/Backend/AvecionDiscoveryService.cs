using Mic_Sample_Demo_01.Services.Backend;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class AvecionDiscoveryService : IAvecionDiscoveryService
{
    private const string NodeManagerBaseUrl = "https://population-member-systematic-belfast.trycloudflare.com/";

    private readonly HttpClient _http;
    private readonly ILogger<AvecionDiscoveryService> _log;

    public AvecionDiscoveryService(HttpClient http, ILogger<AvecionDiscoveryService> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<string> ResolveAsync(string imageName, Action<string>? report = null, CancellationToken ct = default)
    {
        var infoUrl = $"{NodeManagerBaseUrl}/info";

        void LogStep(string message)
        {
            _log.LogInformation(message);
            report?.Invoke(message);
        }

        try
        {
            LogStep($"GET {infoUrl}");

            using var response = await _http.GetAsync(infoUrl, ct);

            LogStep($"GET /info -> {(int)response.StatusCode} {response.ReasonPhrase}");

            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            if (!doc.RootElement.TryGetProperty("aim", out var aimBlock) ||
                !aimBlock.TryGetProperty("aims", out var aims) ||
                aims.ValueKind != JsonValueKind.Array)
            {
                const string msg = "Discovery response missing aim.aims[]";
                LogStep(msg);
                throw new InvalidOperationException(msg);
            }

            foreach (var aim in aims.EnumerateArray())
            {
                string? currentImage = aim.TryGetProperty("image_name", out var imgEl)
                    ? imgEl.GetString()
                    : null;

                if (!string.Equals(currentImage, imageName, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!aim.TryGetProperty("slot", out var slotEl) || slotEl.ValueKind != JsonValueKind.Number)
                {
                    string msg = $"AIM '{imageName}' found but slot is missing.";
                    LogStep(msg);
                    throw new InvalidOperationException(msg);
                }

                int slot = slotEl.GetInt32();
                string inferUrl = $"{NodeManagerBaseUrl}/aim/{slot}/infer";

                LogStep($"Resolved image '{imageName}' to slot {slot}");
                LogStep($"Infer URL: {inferUrl}");

                return inferUrl;
            }

            string notFoundMsg = $"AIM '{imageName}' not found in discovery response.";
            LogStep(notFoundMsg);
            throw new InvalidOperationException(notFoundMsg);
        }
        catch (Exception ex)
        {
            LogStep($"Discovery ERROR: {ex.Message}");
            throw;
        }
    }

    public async Task<bool> CheckHealthAsync(string inferUrl, Action<string>? report = null, CancellationToken ct = default)
    {
        void Report(string message)
        {
            _log.LogInformation(message);
            report?.Invoke(message);
        }

        if (string.IsNullOrWhiteSpace(inferUrl))
            throw new ArgumentException("inferUrl is required.", nameof(inferUrl));

        if (!Uri.TryCreate(inferUrl, UriKind.Absolute, out var inferUri))
            throw new InvalidOperationException($"Infer URL is not absolute: {inferUrl}");

        string[] segments = inferUri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        string slotText = segments.Length >= 2 ? segments[1] : "?";

        Report($"Health check slot={slotText} from infer URL: {inferUrl}");

        string healthUrl = inferUrl.Replace("/infer", "/health", StringComparison.OrdinalIgnoreCase);

        Report($"GET /health [slot={slotText}] -> {healthUrl}");

        using var response = await _http.GetAsync(healthUrl, ct);
        if (!response.IsSuccessStatusCode)
        {
            Report($"GET /health [slot={slotText}] -> {(int)response.StatusCode} {response.ReasonPhrase}");
            return false;
        }
        Report($"GET /health [slot={slotText}] -> {(int)response.StatusCode} {response.ReasonPhrase}");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        bool modelReady =
            doc.RootElement.TryGetProperty("model_ready", out var readyEl) &&
            readyEl.ValueKind == JsonValueKind.True;

        Report($"slot={slotText} model_ready={modelReady}");

        return modelReady;
    }
}