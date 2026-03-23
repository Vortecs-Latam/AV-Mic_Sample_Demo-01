using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public sealed class AvecionInferenceClient : IAvecionInferenceClient
    {
        private readonly HttpClient _http;
        private readonly ILogger<AvecionInferenceClient> _log;

        public AvecionInferenceClient(HttpClient http, ILogger<AvecionInferenceClient> log)
        {
            _http = http;
            _log = log;
        }

        public async Task<InferenceResultEnvelope> InferAsync(
            AvecionAimEndpoint endpoint,
            YAMNetInferRequest request,
            CancellationToken ct = default)
        {
            // Optional health check
            var health = await _http.GetFromJsonAsync<YAMNetHealthResponse>(
                $"{endpoint.BasePath}/health",
                cancellationToken: ct);

            if (health?.ModelReady != true)
                throw new InvalidOperationException("AIM not ready.");

            var json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync(
                $"{endpoint.BasePath}/infer",
                content,
                ct);

            var raw = await response.Content.ReadAsStringAsync(ct);

            _log.LogInformation(
                "Infer → Slot={Slot}, Status={Status}, Size={Size}",
                endpoint.Slot,
                (int)response.StatusCode,
                raw.Length);

            return new InferenceResultEnvelope
            {
                StatusCode = (int)response.StatusCode,
                RawJson = raw,
                Success = response.IsSuccessStatusCode
            };
        }
    }
}
