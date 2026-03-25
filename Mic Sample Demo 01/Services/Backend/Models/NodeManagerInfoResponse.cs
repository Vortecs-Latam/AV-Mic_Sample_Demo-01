using System.Text.Json.Serialization;

namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class NodeManagerInfoResponse
{
    [JsonPropertyName("aim")]
    public NodeManagerAimContainer? Aim { get; set; }
}

public sealed class NodeManagerAimContainer
{
    [JsonPropertyName("aims")]
    public List<NodeManagerAimInfo>? Aims { get; set; }
}

public sealed class NodeManagerAimInfo
{
    [JsonPropertyName("image_name")]
    public string? ImageName { get; set; }

    [JsonPropertyName("slot")]
    public int Slot { get; set; }
}
