using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Services.Backend;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class AudioSamplePipelineService : IAudioSamplePipelineService
    {
        private readonly IAudioSampleCaptureService _capture;
        private readonly IAudioFilteringService _filtering;
        private readonly IAvecionDiscoveryService _discovery;
        private readonly IAudioReplayBufferService _replayBuffer;
        private readonly IAvecionInferenceClient _inferenceClient;
        private readonly ILogger<AudioSamplePipelineService> _log;

        public AudioSamplePipelineService(
            IAudioSampleCaptureService capture,
            IAudioFilteringService filtering,
            IAudioReplayBufferService replayBuffer,
            IAvecionDiscoveryService discovery,
            IAvecionInferenceClient inferenceClient,
            ILogger<AudioSamplePipelineService> log)
        {
            _capture = capture;
            _filtering = filtering;
            _replayBuffer = replayBuffer;
            _discovery = discovery;
            _inferenceClient = inferenceClient;
            _log = log;
        }

        public async Task<AudioPipelineRunResult> RunAsync(
            TimeSpan duration,
            string deviceId,
            CancellationToken ct = default)
        {
            _log.LogInformation(
               "Pipeline run started. DurationMs={DurationMs}, DeviceId={DeviceId}",
               duration.TotalMilliseconds,
               deviceId);

            var captured = await _capture.CaptureAsync(duration, ct);

            _log.LogInformation(
               "Capture completed. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, Samples={Samples}",
               captured.SampleId,
               captured.SampleRate,
               captured.ChannelCount,
               captured.Duration.TotalMilliseconds,
               captured.InterleavedPcm?.Length ?? 0);

            var filtered = await _filtering.FilterAsync(captured, ct);

            _log.LogInformation(
                "Filtering completed. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, MaskedSamples={MaskedSamples}",
                filtered.SampleId,
                filtered.SampleRate,
                filtered.ChannelCount,
                filtered.Duration.TotalMilliseconds,
                filtered.MaskedWaveform?.Length ?? 0);

            var replayClip = new ReplayAudioClip
            {
                Pcm16Bytes = AudioMath.FloatToPcm16Bytes(filtered.MaskedWaveform),
                SampleRate = filtered.SampleRate,
                Channels = filtered.ChannelCount,
                Duration = filtered.Duration,
                Kind = "processed"
            };

            _replayBuffer.StoreLatestProcessed(replayClip);

            _log.LogInformation(
                "Replay clip stored. Bytes={Bytes}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, Kind={Kind}",
                replayClip.Pcm16Bytes?.Length ?? 0,
                replayClip.SampleRate,
                replayClip.Channels,
                replayClip.Duration.TotalMilliseconds,
                replayClip.Kind);

            var endpoint = await _discovery.ResolveAsync("yamnet-classifier", ct);


            _log.LogInformation(
                "Discovery resolved endpoint. Endpoint={Endpoint}",
                endpoint);

            var request = new YAMNetInferRequest
            {
                DeviceId = deviceId,
                Timestamp = filtered.TimestampUtc.UtcDateTime.ToString("O"),
                SampleRate = filtered.SampleRate,
                Channels = filtered.ChannelCount,
                DurationSec = filtered.Duration.TotalSeconds,
                MaskedWaveform = filtered.MaskedWaveform
            };

            _log.LogInformation(
              "Sending inference request. DeviceId={DeviceId}, SampleRate={SampleRate}, Channels={Channels}, DurationSec={DurationSec}, WaveformSamples={WaveformSamples}",
              request.DeviceId,
              request.SampleRate,
              request.Channels,
              request.DurationSec,
              request.MaskedWaveform?.Length ?? 0);

            var response = await _inferenceClient.InferAsync(endpoint, request, ct);
                  
            _log.LogInformation("Pipeline run completed successfully.");

            return new AudioPipelineRunResult
            {
                Sample = filtered,
                Reason = null
            };
        }
    }
}
