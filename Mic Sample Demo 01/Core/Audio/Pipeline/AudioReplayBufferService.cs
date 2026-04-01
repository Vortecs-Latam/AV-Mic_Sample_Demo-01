using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public sealed class AudioReplayBufferService : IAudioReplayBufferService
{
    private ReplayAudioClip? _latestRecorded;
    private ReplayAudioClip? _latestProcessed;

    public void StoreLatestRecorded(ReplayAudioClip clip)
        => _latestRecorded = clip;

    public void StoreLatestProcessed(ReplayAudioClip clip)
        => _latestProcessed = clip;

    public ReplayAudioClip? GetLatestRecorded()
        => _latestRecorded;

    public ReplayAudioClip? GetLatestProcessed()
        => _latestProcessed;

    public ReplayAudioClip? GetLatestAvailable()
        => _latestProcessed ?? _latestRecorded;

    public bool HasRecordedClip => _latestRecorded is not null;
    public bool HasProcessedClip => _latestProcessed is not null;

    public void Clear()
    {
        _latestRecorded = null;
        _latestProcessed = null;
    }
}
