namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public enum VoiceFilterProviderKind
    {
        NativePreferred = 0,
        None = 1,
        SoftwareAlgo1 = 2,
        SoftwareAlgo2 = 3,
        NativeAndroid = 4,
        NativeWindows = 5,
        NativeMac = 6,
        NativeIos = 7
    }

    public sealed record VoiceFilterRequest(
        float[] Mono16KhzWaveform,
        int SampleRate,
        int ChannelCount,
        TimeSpan Duration,
        string SourceProvider
    );

    public sealed record VoiceFilterResult(
        float[] MaskedWaveform,
        string ProcessingMode,
        string FilterProvider,
        int SpeechFrames,
        int TotalFrames
    );
}
