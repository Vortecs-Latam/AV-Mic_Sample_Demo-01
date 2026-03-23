using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    using System.Text.Json.Serialization;

    namespace Mic_Sample_Demo_01.Services.Backend;

    public sealed class YAMNetInferRequest
    {
        [JsonPropertyName("device_id")]
        public string DeviceId { get; set; } = "";

        [JsonPropertyName("timestamp")]
        public string Timestamp { get; set; } = "";

        [JsonPropertyName("sample_rate")]
        public int SampleRate { get; set; }

        [JsonPropertyName("channels")]
        public int Channels { get; set; }

        [JsonPropertyName("duration_sec")]
        public double DurationSec { get; set; }

        [JsonPropertyName("masked_waveform")]
        public float[] MaskedWaveform { get; set; } = [];

        [JsonPropertyName("doa_deg")]
        public double? DoaDeg { get; set; }

        [JsonPropertyName("sdk_version")]
        public string SdkVersion { get; set; } = "0.1";
    }

    public sealed class YAMNetHealthResponse
    {
        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("model_ready")]
        public bool ModelReady { get; set; }
    }

    public sealed class NodeManagerInfoResponse
    {
        [JsonPropertyName("aim")]
        public AimContainer? Aim { get; set; }

        public sealed class AimContainer
        {
            [JsonPropertyName("aims")]
            public List<AimInfo> Aims { get; set; } = [];
        }

        public sealed class AimInfo
        {
            [JsonPropertyName("image_name")]
            public string? ImageName { get; set; }

            [JsonPropertyName("slot")]
            public int Slot { get; set; }

            [JsonPropertyName("port")]
            public int Port { get; set; }

            [JsonPropertyName("status")]
            public string? Status { get; set; }
        }
    }

    public sealed class InferenceResultEnvelope
    {
        public int StatusCode { get; set; }
        public string RawJson { get; set; } = "";
        public bool Success { get; set; }
    }
}
