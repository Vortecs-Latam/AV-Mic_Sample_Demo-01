using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Services.Backend.Mic_Sample_Demo_01.Services.Backend;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class AudioUploadService : IAudioUploadService
{
    private readonly HttpClient _http;
    private readonly ILogger<AudioUploadService> _log;

    public AudioUploadService(HttpClient http, ILogger<AudioUploadService> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<InferenceResultEnvelope> UploadAsync(
        FilteredAudioSample sample,
        string deviceId,
        CancellationToken ct = default)
    {
        int slot = await DiscoverSlotAsync(ct);
        bool ready = await CheckHealthAsync(slot, ct);

        if (!ready)
            throw new InvalidOperationException("YAMNet AIM is not ready.");

        var request = new YAMNetInferRequest
        {
            DeviceId = deviceId,
            Timestamp = sample.TimestampUtc.UtcDateTime.ToString("O"),
            SampleRate = sample.SampleRate,
            Channels = sample.ChannelCount,
            DurationSec = sample.Duration.TotalSeconds,
            MaskedWaveform = sample.MaskedWaveform,
            DoaDeg = sample.DoaDeg,
            SdkVersion = "0.1"
        };

        var json = JsonSerializer.Serialize(request);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync($"/aim/{slot}/infer", content, ct);
        var raw = await response.Content.ReadAsStringAsync(ct);

        _log.LogInformation(
            "Upload finished. StatusCode={StatusCode}, PayloadChars={Chars}",
            (int)response.StatusCode,
            raw.Length);

        return new InferenceResultEnvelope
        {
            StatusCode = (int)response.StatusCode,
            RawJson = raw,
            Success = response.IsSuccessStatusCode
        };
    }

    private async Task<int> DiscoverSlotAsync(CancellationToken ct)
    {
        var info = await _http.GetFromJsonAsync<NodeManagerInfoResponse>("/info", cancellationToken: ct)
                   ?? throw new InvalidOperationException("Node Manager /info returned no data.");

        var aim = info.Aim?.Aims?.FirstOrDefault(x => x.ImageName == "yamnet-classifier");

        if (aim is null)
            throw new InvalidOperationException("yamnet-classifier slot not found.");

        return aim.Slot;
    }

    private async Task<bool> CheckHealthAsync(int slot, CancellationToken ct)
    {
        var health = await _http.GetFromJsonAsync<YAMNetHealthResponse>(
            $"/aim/{slot}/health",
            cancellationToken: ct);

        return health?.ModelReady == true;
    }
}
