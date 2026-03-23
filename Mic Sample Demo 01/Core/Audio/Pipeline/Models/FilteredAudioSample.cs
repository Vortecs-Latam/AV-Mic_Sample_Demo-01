using System;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models
{
    public sealed class FilteredAudioSample
    {
        /// <summary>
        /// Processed / masked PCM16 audio data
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
        /// Timestamp when the sample was captured (UTC recommended)
        /// </summary>
        public DateTimeOffset Timestamp { get; init; }

        /// <summary>
        /// Optional: indicates if masking/filtering altered the waveform
        /// </summary>
        public bool IsModified { get; init; }

        /// <summary>
        /// Optional: provider name (for traceability in pipeline)
        /// </summary>
        public string? SourceProvider { get; init; }
    }
}