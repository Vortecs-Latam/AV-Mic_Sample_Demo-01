namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class PassthroughVoiceFilterProvider : IVoiceFilterProvider
    {
        public VoiceFilterProviderKind Kind => VoiceFilterProviderKind.None;
        public string Name => "None";
        public bool IsAvailable => true;

        public Task<VoiceFilterResult> ApplyAsync(VoiceFilterRequest request, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new VoiceFilterResult(
                MaskedWaveform: AudioMath.CopyArray(request.Mono16KhzWaveform),
                ProcessingMode: "no_voice_filter",
                FilterProvider: Name,
                SpeechFrames: 0,
                TotalFrames: request.Mono16KhzWaveform.Length == 0 ? 0 : request.Mono16KhzWaveform.Length / (request.SampleRate * VoiceFilterMasking.DefaultFrameDurationMs / 1000)));
        }
    }
}
