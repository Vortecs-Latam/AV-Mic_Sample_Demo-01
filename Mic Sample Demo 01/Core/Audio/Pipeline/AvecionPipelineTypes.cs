using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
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

    public sealed record FilteredAudioSample(
        string SampleId,
        DateTimeOffset TimestampUtc,
        int SampleRate,
        int ChannelCount,
        TimeSpan Duration,
        float[] MaskedWaveform,
        string ProcessingMode,
        string SourceProvider,
        double? DoaDeg = null
    );

    public sealed record AudioPipelineDiagnostics(
        bool CaptureStarted,
        bool CaptureCompleted,
        bool FilterApplied,
        bool UploadSucceeded,
        bool ResponseSucceeded,
        int SampleCount,
        int PayloadBytes,
        int SampleRate,
        int ChannelCount,
        double DurationMs,
        string? ProviderName,
        string? ContentType,
        int? StatusCode,
        string? ErrorMessage
    );


}
