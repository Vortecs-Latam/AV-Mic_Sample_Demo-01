namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models
{
    /// <summary>
    /// Represents an audio sample that has been processed for backend consumption,
    /// typically with voice content suppressed or removed.
    /// This may or may not be directly replayable depending on implementation.
    /// </summary>
    public sealed class MaskedAudioSample
    {
        /// <summary>
        /// Masked or transformed audio data (commonly PCM16 bytes for now).
        /// Future versions may use other encodings or feature representations.
        /// </summary>
        public byte[] Data { get; init; } = Array.Empty<byte>();

        /// <summary>
        /// Sample rate in Hz (e.g., 16000, 44100)
        /// </summary>
        public int SampleRate { get; init; }

        /// <summary>
        /// Number of audio channels (1 = mono, 2 = stereo)
        /// </summary>
        public int Channels { get; init; }

        /// <summary>
        /// Duration of the audio sample
        /// </summary>
        public TimeSpan Duration { get; init; }

        /// <summary>
        /// Timestamp when the original audio was captured (UTC recommended)
        /// </summary>
        public DateTimeOffset Timestamp { get; init; }

        /// <summary>
        /// Indicates whether voice content was successfully suppressed or masked
        /// </summary>
        public bool VoiceSuppressed { get; init; }

        /// <summary>
        /// Optional: description of the masking strategy used
        /// (e.g., "AmplitudeGate", "FullMute", "VAD_v1", etc.)
        /// </summary>
        public string? MaskingStrategy { get; init; }

        /// <summary>
        /// Optional: provider name for traceability (Android, Windows, Mock, etc.)
        /// </summary>
        public string? SourceProvider { get; init; }
    }
}