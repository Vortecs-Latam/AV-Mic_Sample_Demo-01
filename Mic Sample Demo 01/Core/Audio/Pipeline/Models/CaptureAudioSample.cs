using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models
{
    public sealed record CapturedAudioSample(
        string SampleId,
        DateTimeOffset TimestampUtc,
        int SampleRate,
        int ChannelCount,
        int BitsPerSample,
        float[] InterleavedPcm,
        TimeSpan Duration,
        string SourceProvider
    );
}
