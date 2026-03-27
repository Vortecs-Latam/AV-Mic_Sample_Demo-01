using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;


namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public sealed class AudioReplayBufferService : IAudioReplayBufferService
{
    private ReplayAudioClip? _latestProcessed;

    public void StoreLatestProcessed(ReplayAudioClip clip)
        => _latestProcessed = clip;

    public ReplayAudioClip? GetLatestProcessed()
        => _latestProcessed;

    public bool HasProcessedClip => _latestProcessed is not null;

    public void Clear() => _latestProcessed = null;
}
