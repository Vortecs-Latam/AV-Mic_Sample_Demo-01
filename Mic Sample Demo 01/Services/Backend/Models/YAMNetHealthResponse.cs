using System.Text.Json.Serialization;

namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class YAMNetHealthResponse
{
    [JsonPropertyName("model_ready")]
    public bool ModelReady { get; set; }
}