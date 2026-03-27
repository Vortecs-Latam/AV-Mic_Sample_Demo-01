using System.Text.Json.Serialization;

namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class YAMNetInferRequest
{
    [JsonPropertyName("device_id")]
    public string DeviceId { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = string.Empty;

    [JsonPropertyName("sample_rate")]
    public int SampleRate { get; set; }

    [JsonPropertyName("channels")]
    public int Channels { get; set; }

    [JsonPropertyName("duration_sec")]
    public double DurationSec { get; set; }

    [JsonPropertyName("masked_waveform")]
    public float[] MaskedWaveform { get; set; } = Array.Empty<float>();

    [JsonPropertyName("doa_deg")]
    public double? DoaDeg { get; set; }

    [JsonPropertyName("geo")]
    public GeoPoint? Geo { get; set; }

    [JsonPropertyName("sdk_version")]
    public string SdkVersion { get; set; } = "0.1";
}

public sealed class GeoPoint
{
    [JsonPropertyName("lat")]
    public double Lat { get; set; }

    [JsonPropertyName("lon")]
    public double Lon { get; set; }
}