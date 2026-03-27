namespace Mic_Sample_Demo_01.Services.Backend;

public sealed class InferenceResultEnvelope
{
    public int StatusCode { get; set; }
    public string RawJson { get; set; } = string.Empty;
    public bool Success { get; set; }
}
