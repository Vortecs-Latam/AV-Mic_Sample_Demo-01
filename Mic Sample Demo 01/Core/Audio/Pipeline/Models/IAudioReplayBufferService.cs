namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public interface IAudioReplayBufferService
{
    void StoreLatestRecorded(ReplayAudioClip clip);
    void StoreLatestProcessed(ReplayAudioClip clip);
    ReplayAudioClip? GetLatestRecorded();
    ReplayAudioClip? GetLatestProcessed();
    ReplayAudioClip? GetLatestAvailable();
    bool HasRecordedClip { get; }
    bool HasProcessedClip { get; }
    void Clear();
}
