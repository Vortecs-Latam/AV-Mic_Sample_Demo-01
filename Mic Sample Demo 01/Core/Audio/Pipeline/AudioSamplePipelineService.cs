using Mic_Sample_Demo_01.Core.Audio.Pipeline;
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

        public async Task<AudioPipelineRunResult> RunAsync(TimeSpan duration, string deviceId, Action<string>? report = null, CancellationToken ct = default)
        {
            _log.LogInformation(
                "Filtered-submit pipeline started. DurationMs={DurationMs}, DeviceId={DeviceId}",
                duration.TotalMilliseconds,
                deviceId);

            var captured = await _capture.CaptureAsync(duration, ct);
            return await RunAsync(captured, deviceId, report, ct);
        }

        public async Task<AudioPipelineRunResult> RunAsync(CapturedAudioSample captured, string deviceId, Action<string>? report = null, CancellationToken ct = default)
        {
            if (captured.InterleavedPcm is null || captured.InterleavedPcm.Length == 0)
                throw new InvalidOperationException("Captured sample contains no PCM data.");

            _log.LogInformation(
                "Filtered-submit capture ready. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, Samples={Samples}",
                captured.SampleId,
                captured.SampleRate,
                captured.ChannelCount,
                captured.Duration.TotalMilliseconds,
                captured.InterleavedPcm?.Length ?? 0);

            var filtered = await _filtering.FilterAsync(captured, VoiceFilterProviderKind.NativePreferred, ct);

            _log.LogInformation(
                "Filtered-submit filtering completed. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, MaskedSamples={MaskedSamples}, Mode={Mode}, Source={SourceProvider}",
                filtered.SampleId,
                filtered.SampleRate,
                filtered.ChannelCount,
                filtered.Duration.TotalMilliseconds,
                filtered.MaskedWaveform?.Length ?? 0,
                filtered.ProcessingMode,
                filtered.SourceProvider);

            return await SubmitNormalizedSampleAsync(
                filtered,
                deviceId,
                replayKind: "voice_filtered",
                successReason: "filtered_submit_ok",
                report,
                ct);
        }

        public async Task<AudioPipelineRunResult> RunDirectSubmitAsync(TimeSpan duration, string deviceId, Action<string>? report = null, CancellationToken ct = default)
        {
            _log.LogInformation(
                "Direct-submit pipeline started. DurationMs={DurationMs}, DeviceId={DeviceId}",
                duration.TotalMilliseconds,
                deviceId);

            var captured = await _capture.CaptureAsync(duration, ct);
            return await RunDirectSubmitAsync(captured, deviceId, report, ct);
        }

        public async Task<AudioPipelineRunResult> RunDirectSubmitAsync(CapturedAudioSample captured, string deviceId, Action<string>? report = null, CancellationToken ct = default)
        {
            _log.LogInformation(
                "Direct-submit capture ready. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, Samples={Samples}",
                captured.SampleId,
                captured.SampleRate,
                captured.ChannelCount,
                captured.Duration.TotalMilliseconds,
                captured.InterleavedPcm?.Length ?? 0);

            float[] directWaveform = NormalizeForBackend(
                captured.InterleavedPcm,
                captured.SampleRate,
                captured.ChannelCount,
                captured.Duration.TotalSeconds);

            var directSample = new FilteredAudioSample(
                SampleId: captured.SampleId,
                TimestampUtc: captured.TimestampUtc,
                SampleRate: 16000,
                ChannelCount: 1,
                Duration: TimeSpan.FromSeconds((double)directWaveform.Length / 16000.0),
                MaskedWaveform: directWaveform,
                ProcessingMode: "direct_identity_mask_no_vad",
                SourceProvider: captured.SourceProvider,
                DoaDeg: null);

            return await SubmitNormalizedSampleAsync(
                directSample,
                deviceId,
                replayKind: "direct_submit",
                successReason: "direct_submit_ok",
                report,
                ct);
        }

        public async Task<AudioPipelineRunResult> RunTestWaveformSubmitAsync(string deviceId, Action<string>? report = null, CancellationToken ct = default)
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

            ValidateBackendWaveform(waveform, sampleRate, channels, durationSec);

            var sample = new FilteredAudioSample(
                SampleId: $"test_waveform_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}",
                TimestampUtc: DateTimeOffset.UtcNow,
                SampleRate: sampleRate,
                ChannelCount: channels,
                Duration: TimeSpan.FromSeconds(durationSec),
                MaskedWaveform: waveform,
                ProcessingMode: "direct_test_waveform",
                SourceProvider: nameof(WaveformGenerator),
                DoaDeg: null);

            Report($"Synthetic waveform ready: {sample.MaskedWaveform.Length} samples @ {sample.SampleRate} Hz");

            return await SubmitNormalizedSampleAsync(
                sample,
                deviceId,
                replayKind: "test_waveform_submit",
                successReason: "test_waveform_ok",
                report,
                ct);
        }

        public async Task<FilteredAudioSample> FilterRecordedSampleAsync(CapturedAudioSample captured, Action<string>? report = null, CancellationToken ct = default)
        {
            if (captured.InterleavedPcm is null || captured.InterleavedPcm.Length == 0)
                throw new InvalidOperationException("Captured sample contains no PCM data.");

            void Report(string message)
            {
                _log.LogInformation(message);
                report?.Invoke(message);
            }

            _log.LogInformation(
                "Filter-only pipeline started. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, Samples={Samples}",
                captured.SampleId,
                captured.SampleRate,
                captured.ChannelCount,
                captured.Duration.TotalMilliseconds,
                captured.InterleavedPcm?.Length ?? 0);

            Report("Voice filtering started...");

            var filtered = await _filtering.FilterAsync(captured, VoiceFilterProviderKind.NativePreferred, ct);

            _log.LogInformation(
                "Filter-only pipeline completed. SampleId={SampleId}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}, MaskedSamples={MaskedSamples}, Mode={Mode}, Source={SourceProvider}",
                filtered.SampleId,
                filtered.SampleRate,
                filtered.ChannelCount,
                filtered.Duration.TotalMilliseconds,
                filtered.MaskedWaveform?.Length ?? 0,
                filtered.ProcessingMode,
                filtered.SourceProvider);

            if (filtered.MaskedWaveform is null || filtered.MaskedWaveform.Length == 0)
                throw new InvalidOperationException("Voice filtering returned empty waveform.");

            var replayClip = new ReplayAudioClip
            {
                Pcm16Bytes = AudioMath.FloatToPcm16Bytes(filtered.MaskedWaveform),
                SampleRate = filtered.SampleRate,
                Channels = filtered.ChannelCount,
                Duration = filtered.Duration,
                Kind = "voice_filtered"
            };

            _replayBuffer.StoreLatestProcessed(replayClip);

            _log.LogInformation(
                "Replay clip stored. Kind={Kind}, Bytes={Bytes}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}",
                replayClip.Kind,
                replayClip.Pcm16Bytes?.Length ?? 0,
                replayClip.SampleRate,
                replayClip.Channels,
                replayClip.Duration.TotalMilliseconds);

            Report("Voice filtering OK");

            return filtered;
        }

        private async Task<AudioPipelineRunResult> SubmitNormalizedSampleAsync(FilteredAudioSample sample, string deviceId, string replayKind, string successReason, Action<string>? report, CancellationToken ct)
        {
            void Report(string message)
            {
                _log.LogInformation(message);
                report?.Invoke(message);
            }

            ValidateBackendWaveform(
                sample.MaskedWaveform,
                sample.SampleRate,
                sample.ChannelCount,
                sample.Duration.TotalSeconds);

            Report("GET /info ...");
            var endpoint = await _discovery.ResolveAsync("yamnet-classifier", report, ct);


            //Report(" shortcircuited - GET /info ...");
            //var endpoint = "https://cab-ids-stephanie-acquired.trycloudfare.com/aim/1/infer"; //await _discovery.ResolveAsync("yamnet-classifier", report, ct);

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

            Report($"Waveform ready: {request.MaskedWaveform.Length} samples @ {request.SampleRate} Hz, mode={sample.ProcessingMode}");
            Report("POST /infer ...");
            var response = await _inferenceClient.InferAsync(endpoint, request, report, ct);

            var replayClip = new ReplayAudioClip
            {
                Pcm16Bytes = AudioMath.FloatToPcm16Bytes(sample.MaskedWaveform),
                SampleRate = sample.SampleRate,
                Channels = sample.ChannelCount,
                Duration = sample.Duration,
                Kind = replayKind
            };

            _replayBuffer.StoreLatestProcessed(replayClip);

            _log.LogInformation(
                "Replay clip stored. Kind={Kind}, Bytes={Bytes}, SampleRate={SampleRate}, Channels={Channels}, DurationMs={DurationMs}",
                replayClip.Kind,
                replayClip.Pcm16Bytes?.Length ?? 0,
                replayClip.SampleRate,
                replayClip.Channels,
                replayClip.Duration.TotalMilliseconds);

            _log.LogInformation(
                "Submit completed successfully. Kind={Kind}, ProcessingMode={ProcessingMode}, SourceProvider={SourceProvider}",
                replayKind,
                sample.ProcessingMode,
                sample.SourceProvider);

            return new AudioPipelineRunResult
            {
                Sample = sample,
                Reason = successReason,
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
                Array.Resize(ref mono16k, expectedSamples);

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