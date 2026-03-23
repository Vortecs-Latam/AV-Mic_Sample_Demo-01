using System;
using System.Collections.Generic;
using System.Text;
using global::Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

    public sealed class AudioSampleCaptureService : IAudioSampleCaptureService
    {
        private readonly AudioSessionService _audioSession;
        private readonly ILogger<AudioSampleCaptureService> _log;

        public AudioSampleCaptureService(
            AudioSessionService audioSession,
            ILogger<AudioSampleCaptureService> log)
        {
            _audioSession = audioSession;
            _log = log;
        }

        public async Task<CapturedAudioSample> CaptureAsync(
            TimeSpan duration,
            CancellationToken ct = default)
        {
            _log.LogInformation("Capture started for {DurationMs} ms", duration.TotalMilliseconds);

            // This method assumes AudioSessionService will expose a bounded sample capture API.
            // If it doesn't yet exist, that's the first extension point to add.
            var raw = await _audioSession.CaptureSampleAsync(duration, ct);

        // raw should expose:
        // raw.SampleRate
        // raw.ChannelCount
        // raw.BitsPerSample
        // raw.PcmFloata
        // raw.ProviderName

        var mono16k = AudioResampleHelpers.ToMono16Khz(
            raw.InterleavedPcm,
            raw.SampleRate,
            raw.ChannelCount);
                

            var actualDuration = TimeSpan.FromSeconds((double)mono16k.Length / 16000.0);

            _log.LogInformation(
                "Capture completed. Frames={Frames}, DurationMs={DurationMs}, Provider={Provider}",
                mono16k.Length,
                actualDuration.TotalMilliseconds,
                raw.SourceProvider);

            return new CapturedAudioSample(
                SampleId: Guid.NewGuid().ToString("N"),
                TimestampUtc: DateTimeOffset.UtcNow,
                SampleRate: 16000,
                ChannelCount: 1,
                BitsPerSample: 32,
                InterleavedPcm: mono16k,
                Duration: actualDuration,
                SourceProvider: raw.SourceProvider
            );
        }

    Task<CapturedAudioSample> IAudioSampleCaptureService.CaptureAsync(TimeSpan duration, CancellationToken ct)
    {
        throw new NotImplementedException();
    }

  
}
