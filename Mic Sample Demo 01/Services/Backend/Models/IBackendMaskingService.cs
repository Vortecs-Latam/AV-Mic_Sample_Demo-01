using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Services.Backend.Models
{
    /// <summary>
    /// Produces a backend-oriented masked audio artifact from a captured raw sample.
    /// This path is intended for privacy-preserving upload, not local replay.
    /// </summary>
    public interface IBackendMaskingService
    {
        Task<MaskedAudioSample> MaskForBackendAsync(
            CapturedAudioSample input,
            CancellationToken ct = default);
    }
}
