using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class AudioFilteringService : IAudioFilteringService
    {
        private const int TargetSampleRate = 16000;
        private const int TargetChannelCount = 1;

        private readonly VoiceFilterProviderFactory _voiceFilterProviderFactory;
        private readonly IVoiceFilterSelectionService _selection;
        private readonly ILogger<AudioFilteringService> _log;

        public AudioFilteringService(
            VoiceFilterProviderFactory voiceFilterProviderFactory,
            IVoiceFilterSelectionService selection,
            ILogger<AudioFilteringService> log)
        {
            _voiceFilterProviderFactory = voiceFilterProviderFactory;
            _selection = selection;
            _log = log;
        }

        public Task<FilteredAudioSample> FilterAsync(CapturedAudioSample input, CancellationToken ct = default)
            => FilterAsync(input, null, ct);

        public async Task<FilteredAudioSample> FilterAsync(
            CapturedAudioSample input,
            VoiceFilterProviderKind? providerKind,
            CancellationToken ct = default)
        {
            if (input is null)
                throw new ArgumentNullException(nameof(input));

            if (input.InterleavedPcm is null || input.InterleavedPcm.Length == 0)
                throw new ArgumentException("Captured sample contains no PCM data.", nameof(input));

            if (input.SampleRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(input), "Captured sample rate must be > 0.");

            if (input.ChannelCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(input), "Captured channel count must be > 0.");

            ct.ThrowIfCancellationRequested();

            _log.LogInformation(
                "Filtering started. SampleId={SampleId}, Rate={SampleRate}, Channels={Channels}, Bits={Bits}, DurationMs={DurationMs}, Samples={SampleCount}, Provider={Provider}",
                input.SampleId,
                input.SampleRate,
                input.ChannelCount,
                input.BitsPerSample,
                input.Duration.TotalMilliseconds,
                input.InterleavedPcm.Length,
                input.SourceProvider);

            float[] mono = input.ChannelCount == 1
                ? AudioMath.CopyArray(input.InterleavedPcm)
                : AudioMath.DownmixInterleavedToMono(input.InterleavedPcm, input.ChannelCount);

            float[] mono16k = input.SampleRate == TargetSampleRate
                ? mono
                : AudioMath.ResampleLinear(mono, input.SampleRate, TargetSampleRate);

            VoiceFilterProviderKind selectedKind = providerKind ?? _selection.SelectedKind;
            var provider = _voiceFilterProviderFactory.Resolve(selectedKind);

            var voiceFilterRequest = new VoiceFilterRequest(
                Mono16KhzWaveform: mono16k,
                SampleRate: TargetSampleRate,
                ChannelCount: TargetChannelCount,
                Duration: TimeSpan.FromSeconds((double)mono16k.Length / TargetSampleRate),
                SourceProvider: input.SourceProvider);

            var providerResult = await provider.ApplyAsync(voiceFilterRequest, ct);

            var output = new FilteredAudioSample(
                SampleId: input.SampleId,
                TimestampUtc: input.TimestampUtc,
                SampleRate: TargetSampleRate,
                ChannelCount: TargetChannelCount,
                Duration: TimeSpan.FromSeconds((double)providerResult.MaskedWaveform.Length / TargetSampleRate),
                MaskedWaveform: providerResult.MaskedWaveform,
                ProcessingMode: providerResult.ProcessingMode,
                SourceProvider: $"{input.SourceProvider} | VoiceFilter={providerResult.FilterProvider}",
                DoaDeg: null);

            _log.LogInformation(
                "Filtering completed. SampleId={SampleId}, SelectedKind={SelectedKind}, Provider={Provider}, Frames={Frames}, SpeechFrames={SpeechFrames}, OutputRate={OutputRate}, OutputChannels={OutputChannels}, MaskedSamples={MaskedSamples}",
                input.SampleId,
                selectedKind,
                providerResult.FilterProvider,
                providerResult.TotalFrames,
                providerResult.SpeechFrames,
                output.SampleRate,
                output.ChannelCount,
                output.MaskedWaveform.Length);

            return output;
        }
    }
}
