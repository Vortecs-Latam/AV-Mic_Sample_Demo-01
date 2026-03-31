using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class SoftwareAlgo2VoiceFilterProvider : IVoiceFilterProvider
    {
        private readonly ILogger<SoftwareAlgo2VoiceFilterProvider> _log;

        public SoftwareAlgo2VoiceFilterProvider(ILogger<SoftwareAlgo2VoiceFilterProvider> log)
        {
            _log = log;
        }

        public VoiceFilterProviderKind Kind => VoiceFilterProviderKind.SoftwareAlgo2;
        public string Name => "SoftwareAlgo2";
        public bool IsAvailable => true;

        public Task<VoiceFilterResult> ApplyAsync(VoiceFilterRequest request, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var detection = VoiceFilterMasking.DetectByAdaptiveEnergy(
                request.Mono16KhzWaveform,
                request.SampleRate,
                detectorName: Name);

            var result = VoiceFilterMasking.ApplySpeechFrames(
                request.Mono16KhzWaveform,
                detection,
                processingMode: "speech_zero_mask_software_algo2",
                providerName: Name);

            _log.LogInformation(
                "Software voice filter 2 applied. Frames={Frames}, SpeechFrames={SpeechFrames}",
                result.TotalFrames,
                result.SpeechFrames);

            return Task.FromResult(result);
        }
    }
}
