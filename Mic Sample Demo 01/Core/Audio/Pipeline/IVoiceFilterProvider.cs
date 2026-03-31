namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IVoiceFilterProvider
    {
        VoiceFilterProviderKind Kind { get; }
        string Name { get; }
        bool IsAvailable { get; }

        Task<VoiceFilterResult> ApplyAsync(
            VoiceFilterRequest request,
            CancellationToken ct = default);
    }
}
