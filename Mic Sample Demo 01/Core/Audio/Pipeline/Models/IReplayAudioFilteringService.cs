using System.Threading;
using System.Threading.Tasks;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    /// <summary>
    /// Produces a replayable PCM audio output from a captured sample.
    /// Intended for local playback, QA, diagnostics, or WAV export later.
    /// </summary>
    public interface IReplayAudioFilteringService
    {
        Task<FilteredAudioSample> FilterForReplayAsync(
            CapturedAudioSample input,
            CancellationToken ct = default);
    }
}
