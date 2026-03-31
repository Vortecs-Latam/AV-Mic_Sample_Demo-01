using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioFilteringService
    {
        Task<FilteredAudioSample> FilterAsync(
            CapturedAudioSample input,
            CancellationToken ct = default);

        Task<FilteredAudioSample> FilterAsync(
            CapturedAudioSample input,
            VoiceFilterProviderKind? providerKind,
            CancellationToken ct = default);
    }
}
