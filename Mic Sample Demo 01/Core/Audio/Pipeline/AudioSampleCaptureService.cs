
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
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

            var raw = await _audioSession.CaptureSampleAsync(duration, ct);

            if (raw.InterleavedPcm is null || raw.InterleavedPcm.Length == 0)
                throw new InvalidOperationException("Capture returned empty PCM data.");

            if (raw.SampleRate <= 0)
                throw new InvalidOperationException("Capture returned invalid sample rate.");

            if (raw.ChannelCount <= 0)
                throw new InvalidOperationException("Capture returned invalid channel count.");

            if (raw.BitsPerSample <= 0)
                throw new InvalidOperationException("Capture returned invalid bits-per-sample.");
                       
            
            _log.LogInformation(
                "Capture completed. RequestedMs={RequestedMs}, ActualMs={ActualMs}, Samples={Samples}, SampleRate={SampleRate}, Channels={Channels}, Bits={Bits}, Provider={Provider}",
                duration.TotalMilliseconds,
                raw.Duration.TotalMilliseconds,
                raw.InterleavedPcm.Length,
                raw.InterleavedPcm.Length / (raw.BitsPerSample / 8),
                raw.SampleRate,
                raw.ChannelCount,
                raw.BitsPerSample,
                raw.SourceProvider);

            return new CapturedAudioSample(
                SampleId: Guid.NewGuid().ToString("N"),
                TimestampUtc: DateTimeOffset.UtcNow,
                SampleRate: raw.SampleRate,
                ChannelCount: raw.ChannelCount,
                BitsPerSample: raw.BitsPerSample,
                InterleavedPcm: raw.InterleavedPcm,
                Duration: raw.Duration,
                SourceProvider: string.IsNullOrWhiteSpace(raw.SourceProvider)
                    ? "unknown"
                    : raw.SourceProvider
            );
    }

    Task<CapturedAudioSample> IAudioSampleCaptureService.CaptureAsync(TimeSpan duration, CancellationToken ct)
     => CaptureAsync(duration, ct);


}
