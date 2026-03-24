namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

public sealed class ReplayAudioClip
{
    public byte[] Pcm16Bytes { get; init; } = Array.Empty<byte>();
    public int SampleRate { get; init; }
    public int Channels { get; init; }
    public TimeSpan Duration { get; init; }
    public string Kind { get; init; } = "processed";
}
