using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio
{
    public sealed class AudioFrame
    {
        // Raw PCM data (float normalized -1..1)
        public float[] Samples { get; init; } = [];

        // Sample rate (e.g., 16000, 48000)
        public int SampleRate { get; init; }

        // Number of channels (1 = mono, 2 = stereo)
        public int Channels { get; init; }

        // Timestamp in seconds or milliseconds (your choice, keep consistent)
        public double Timestamp { get; init; }
    }
}
