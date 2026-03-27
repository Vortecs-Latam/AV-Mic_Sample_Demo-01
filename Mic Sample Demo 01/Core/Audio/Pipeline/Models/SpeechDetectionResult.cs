namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models
{
    public sealed class SpeechDetectionResult
    {
        public bool[] SpeechFrames { get; init; } = Array.Empty<bool>();
        public int SampleRate { get; init; }
        public int FrameDurationMs { get; init; }
        public int TotalFrames { get; init; }
        public int SpeechFrameCount { get; init; }
        public string Detector { get; init; } = "Unknown";
    }
}
