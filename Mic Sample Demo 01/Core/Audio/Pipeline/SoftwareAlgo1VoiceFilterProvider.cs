using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class SoftwareAlgo1VoiceFilterProvider : IVoiceFilterProvider
    {
        private readonly ILogger<SoftwareAlgo1VoiceFilterProvider> _log;

        public SoftwareAlgo1VoiceFilterProvider(ILogger<SoftwareAlgo1VoiceFilterProvider> log)
        {
            _log = log;
        }

        public VoiceFilterProviderKind Kind => VoiceFilterProviderKind.SoftwareAlgo1;
        public string Name => "SoftwareAlgo1";
        public bool IsAvailable => true;

        public Task<VoiceFilterResult> ApplyAsync(VoiceFilterRequest request, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var detection = VoiceFilterMasking.DetectByEnergyAndZeroCrossing(
                request.Mono16KhzWaveform,
                request.SampleRate,
                detectorName: Name);

            var result = VoiceFilterMasking.ApplySpeechFrames(
                request.Mono16KhzWaveform,
                detection,
                processingMode: "speech_zero_mask_software_algo1",
                providerName: Name);

            _log.LogInformation(
                "Software voice filter 1 applied. Frames={Frames}, SpeechFrames={SpeechFrames}",
                result.TotalFrames,
                result.SpeechFrames);

            return Task.FromResult(result);
        }
    }
}
