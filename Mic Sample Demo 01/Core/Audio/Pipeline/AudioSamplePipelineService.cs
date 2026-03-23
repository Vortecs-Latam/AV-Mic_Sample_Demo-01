using Mic_Sample_Demo_01.Services.Backend;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class AudioSamplePipelineService : IAudioSamplePipelineService
    {
        private readonly IAudioSampleCaptureService _capture;
        private readonly IAudioFilteringService _filter;
        private readonly IAvecionDiscoveryService _discovery;
        private readonly IAvecionInferenceClient _client;

        public AudioSamplePipelineService(
            IAudioSampleCaptureService capture,
            IAudioFilteringService filter,
            IAvecionDiscoveryService discovery,
            IAvecionInferenceClient client)
        {
            _capture = capture;
            _filter = filter;
            _discovery = discovery;
            _client = client;
        }

        public async Task<AudioPipelineRunResult> RunAsync(
            TimeSpan duration,
            string deviceId,
            CancellationToken ct = default)
        {
            var captured = await _capture.CaptureAsync(duration, ct);
            var filtered = await _filter.CreateMaskedWaveformAsync(captured, ct);

            var endpoint = await _discovery.ResolveAsync("yamnet-classifier", ct);

            var request = new YAMNetInferRequest
            {
                DeviceId = deviceId,
                Timestamp = filtered.TimestampUtc.UtcDateTime.ToString("O"),
                SampleRate = filtered.SampleRate,
                Channels = filtered.ChannelCount,
                DurationSec = filtered.Duration.TotalSeconds,
                MaskedWaveform = filtered.MaskedWaveform
            };

            var response = await _client.InferAsync(endpoint, request, ct);

            return new AudioPipelineRunResult
            {
                Sample = filtered,
                Reason = null
            };
        }
    }
}
