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

        public async Task<AudioPipelineRunResult> RunAsync(TimeSpan duration, string deviceId, CancellationToken ct = default)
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

            var endpoint = await _discovery.ResolveAsync("yamnet-classifier",null, ct); //null report since we already log discovery steps

            if (!await _discovery.CheckHealthAsync(endpoint, null,ct))
                throw new InvalidOperationException("YAMNet backend is not ready (health check failed or model_ready=false).");

            _log.LogInformation(
                "Discovery resolved endpoint. Endpoint={Endpoint}",
                endpoint);

            float[] backendWaveform = NormalizeForBackend(
                filtered.MaskedWaveform,
                filtered.SampleRate,
                filtered.ChannelCount,
                filtered.Duration.TotalSeconds);

            ValidateBackendWaveform(
                backendWaveform,
                16000,
                1,
                filtered.Duration.TotalSeconds);

            var request = new YAMNetInferRequest
            {
                DeviceId = deviceId,
                Timestamp = filtered.TimestampUtc.UtcDateTime.ToString("O"),
                SampleRate = 16000,
                Channels = 1,
                DurationSec = filtered.Duration.TotalSeconds,
                MaskedWaveform = backendWaveform
            };

            _log.LogInformation(
              "Sending inference request. DeviceId={DeviceId}, SampleRate={SampleRate}, Channels={Channels}, DurationSec={DurationSec}, WaveformSamples={WaveformSamples}",
              request.DeviceId,
              request.SampleRate,
              request.Channels,
              request.DurationSec,
              request.MaskedWaveform?.Length ?? 0);

            var response = await _inferenceClient.InferAsync(endpoint, request,null, ct);

            _log.LogInformation("Pipeline run completed successfully.");

            var backendSample = new FilteredAudioSample(
                SampleId: filtered.SampleId,
                TimestampUtc: filtered.TimestampUtc,
                SampleRate: 16000,
                ChannelCount: 1,
                Duration: filtered.Duration,
                MaskedWaveform: backendWaveform,
                ProcessingMode: filtered.ProcessingMode,
                SourceProvider: filtered.SourceProvider,
                DoaDeg: filtered.DoaDeg
            );

            return new AudioPipelineRunResult
            {
                Sample = backendSample,
                Reason = null,
                ResponsePayload = response
            };
        }

        public async Task<AudioPipelineRunResult> RunDirectSubmitAsync(TimeSpan duration, string deviceId, 
                                                                       Action<string>? report = null, CancellationToken ct = default)
        {
            _log.LogInformation(
                "Direct-submit pipeline started. DurationMs={DurationMs}, DeviceId={DeviceId}",
                duration.TotalMilliseconds,
                deviceId);
            
            void Report(string message)
            {
                _log.LogInformation(message);
                report?.Invoke(message);
            }

            var captured = await _capture.CaptureAsync(duration, ct);

            if (captured.Duration < TimeSpan.FromSeconds(duration.TotalSeconds * 0.98))
            {
                throw new InvalidOperationException(
                    $"Captured duration too short. Requested {duration.TotalSeconds:F2}s, got {captured.Duration.TotalSeconds:F2}s.");
            }

            _log.LogInformation(
                "Direct-submit capture completed. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, Samples={Samples}",
                captured.SampleId,
                captured.SampleRate,
                captured.ChannelCount,
                captured.Duration.TotalMilliseconds,
                captured.InterleavedPcm?.Length ?? 0);

            // Normalize captured audio directly to backend-ready mono 16k float waveform
            float[] directWaveform = NormalizeForBackend(
                captured.InterleavedPcm,
                captured.SampleRate,
                captured.ChannelCount,
                duration.TotalSeconds);

            _log.LogInformation(
                "Direct-submit normalization completed. OutputSamples={OutputSamples}, OutputRate={OutputRate}, OutputChannels={OutputChannels}",
                directWaveform.Length,
                16000,
                1);

            var directSample = new FilteredAudioSample(
                SampleId: captured.SampleId,
                TimestampUtc: captured.TimestampUtc,
                SampleRate: 16000,
                ChannelCount: 1,
                Duration: TimeSpan.FromSeconds((double)directWaveform.Length / 16000.0),
                MaskedWaveform: directWaveform,
                ProcessingMode: "direct_identity_mask_no_vad",
                SourceProvider: captured.SourceProvider,
                DoaDeg: null
            );

            //  validate backend contract before request build
            ValidateBackendWaveform(
                directSample.MaskedWaveform,
                directSample.SampleRate,
                directSample.ChannelCount,
                directSample.Duration.TotalSeconds);

            var replayClip = new ReplayAudioClip
            {
                Pcm16Bytes = AudioMath.FloatToPcm16Bytes(directSample.MaskedWaveform),
                SampleRate = directSample.SampleRate,
                Channels = directSample.ChannelCount,
                Duration = directSample.Duration,
                Kind = "direct"
            };

            _replayBuffer.StoreLatestProcessed(replayClip);

            _log.LogInformation(
                "Direct-submit replay clip stored. Bytes={Bytes}, SampleRate={SampleRate}, Channels={Channels}, Kind={Kind}",
                replayClip.Pcm16Bytes?.Length ?? 0,
                replayClip.SampleRate,
                replayClip.Channels,
                replayClip.Kind);

            Report("GET /info ...");
            var endpoint = await _discovery.ResolveAsync("yamnet-classifier", report, ct);

            //  health check before infer
            Report("GET /health ...");
            if (!await _discovery.CheckHealthAsync(endpoint,report, ct))
                throw new InvalidOperationException("YAMNet backend is not ready (health check failed or model_ready=false).");

            _log.LogInformation(
                "Direct-submit discovery resolved endpoint. Endpoint={Endpoint}",
                endpoint);

            var request = new YAMNetInferRequest
            {
                DeviceId = deviceId,
                Timestamp = directSample.TimestampUtc.UtcDateTime.ToString("O"),
                SampleRate = directSample.SampleRate,
                Channels = directSample.ChannelCount,
                DurationSec = directSample.Duration.TotalSeconds,
                MaskedWaveform = directSample.MaskedWaveform
            };

            _log.LogInformation(
                "Direct-submit sending inference request. DeviceId={DeviceId}, SampleRate={SampleRate}, Channels={Channels}, DurationSec={DurationSec}, WaveformSamples={WaveformSamples}",
                request.DeviceId,
                request.SampleRate,
                request.Channels,
                request.DurationSec,
                request.MaskedWaveform?.Length ?? 0);

            Report("POST /infer ...");
            var response = await _inferenceClient.InferAsync(endpoint, request, report,ct);

            _log.LogInformation("Direct-submit pipeline completed successfully.");

            return new AudioPipelineRunResult
            {
                Sample = directSample,
                Reason = "direct_submit_ok",
                ResponsePayload = response
            };
        }
        public async Task<AudioPipelineRunResult> RunTestWaveformSubmitAsync(
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default)
        {
            _log.LogInformation(
                "Test-waveform submit started. DeviceId={DeviceId}",
                deviceId);

            void Report(string message)
            {
                _log.LogInformation(message);
                report?.Invoke(message);
            }

            Report("Generating synthetic test waveform...");

            var generated = WaveformGenerator.GenerateWaveform();
            var waveform = generated.ConvertAll(static x => (float)x).ToArray();
            const int sampleRate = 16000;
            const int channels = 1;
            const double durationSec = 10.0;

            ValidateBackendWaveform(
                waveform,
                sampleRate,
                channels,
                durationSec);

            var sample = new FilteredAudioSample(
                SampleId: $"test_waveform_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}",
                TimestampUtc: DateTimeOffset.UtcNow,
                SampleRate: sampleRate,
                ChannelCount: channels,
                Duration: TimeSpan.FromSeconds(durationSec),
                MaskedWaveform: waveform,
                ProcessingMode: "direct_test_waveform",
                SourceProvider: nameof(WaveformGenerator),
                DoaDeg: null
            );

            var replayClip = new ReplayAudioClip
            {
                Pcm16Bytes = AudioMath.FloatToPcm16Bytes(sample.MaskedWaveform),
                SampleRate = sample.SampleRate,
                Channels = sample.ChannelCount,
                Duration = sample.Duration,
                Kind = "test_waveform"
            };

            _replayBuffer.StoreLatestProcessed(replayClip);

            _log.LogInformation(
                "Test-waveform replay clip stored. Bytes={Bytes}, SampleRate={SampleRate}, Channels={Channels}, Kind={Kind}",
                replayClip.Pcm16Bytes?.Length ?? 0,
                replayClip.SampleRate,
                replayClip.Channels,
                replayClip.Kind);

            Report("GET /info ...");
            var endpoint = await _discovery.ResolveAsync("yamnet-classifier", report, ct);

            Report("GET /health ...");
            if (!await _discovery.CheckHealthAsync(endpoint, report, ct))
                throw new InvalidOperationException("YAMNet backend is not ready (health check failed or model_ready=false).");

            var request = new YAMNetInferRequest
            {
                DeviceId = deviceId,
                Timestamp = sample.TimestampUtc.UtcDateTime.ToString("O"),
                SampleRate = sample.SampleRate,
                Channels = sample.ChannelCount,
                DurationSec = sample.Duration.TotalSeconds,
                MaskedWaveform = sample.MaskedWaveform
            };

            Report($"Synthetic waveform ready: {request.MaskedWaveform.Length} samples @ {request.SampleRate} Hz");

            var response = await _inferenceClient.InferAsync(endpoint, request, report, ct);

            _log.LogInformation("Test-waveform submit completed successfully.");

            return new AudioPipelineRunResult
            {
                Sample = sample,
                Reason = null,
                ResponsePayload = response
            };
        }

        private static float[] NormalizeForBackend(float[] interleavedPcm, int sampleRate, int channelCount, double durationSec)
        {
            if (interleavedPcm is null || interleavedPcm.Length == 0)
                return Array.Empty<float>();

            float[] mono = channelCount == 1
                ? AudioMath.CopyArray(interleavedPcm)
                : AudioMath.DownmixInterleavedToMono(interleavedPcm, channelCount);

            float[] mono16k = sampleRate == 16000
                ? mono
                : AudioMath.ResampleLinear(mono, sampleRate, 16000);

            for (int i = 0; i < mono16k.Length; i++)
            {
                float v = mono16k[i];

                if (v > 1f) v = 1f;
                else if (v < -1f) v = -1f;

                v = (float)Math.Round(v, 6, MidpointRounding.AwayFromZero);

                if (v > 1f) v = 1f;
                else if (v < -1f) v = -1f;

                mono16k[i] = v;
            }

            int expectedSamples = (int)Math.Round(16000d * durationSec, MidpointRounding.AwayFromZero);

            if (expectedSamples > 0 && mono16k.Length != expectedSamples)
            {
                Array.Resize(ref mono16k, expectedSamples);
            }

            return mono16k;
        }

        private static void ValidateBackendWaveform(float[] waveform, int sampleRate, int channels, double durationSec)
        {
            if (sampleRate != 16000)
                throw new InvalidOperationException($"Backend requires sample_rate=16000, got {sampleRate}.");

            if (channels != 1)
                throw new InvalidOperationException($"Backend requires channels=1, got {channels}.");

            if (waveform is null || waveform.Length == 0)
                throw new InvalidOperationException("Backend waveform is empty.");

            for (int i = 0; i < waveform.Length; i++)
            {
                float v = waveform[i];
                if (v < -1f || v > 1f)
                    throw new InvalidOperationException($"Waveform value out of range at index {i}: {v}");
            }

            double expected = sampleRate * durationSec;
            double min = expected * 0.98;
            double max = expected * 1.02;

            if (waveform.Length < min || waveform.Length > max)
            {
                throw new InvalidOperationException(
                    $"Waveform length mismatch. Got {waveform.Length}, expected about {expected:F0} for duration {durationSec:F3}s.");
            }

            if (Math.Abs(durationSec - 10.0) < 0.001 && waveform.Length != 160000)
            {
                throw new InvalidOperationException(
                    $"10-second demo requires exactly 160000 samples, got {waveform.Length}.");
            }
        }
    }
           
}
