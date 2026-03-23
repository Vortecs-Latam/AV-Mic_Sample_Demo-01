namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

public sealed record RawCapturedAudioSample(
    float[] InterleavedPcm,
    int SampleRate,
    int ChannelCount,
    int BitsPerSample,
    TimeSpan Duration,
    string SourceProvider
);