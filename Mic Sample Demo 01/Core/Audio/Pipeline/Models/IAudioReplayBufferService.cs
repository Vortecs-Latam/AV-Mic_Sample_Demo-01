namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public interface IAudioReplayBufferService
{
    void StoreLatestProcessed(ReplayAudioClip clip);
    ReplayAudioClip? GetLatestProcessed();
    bool HasProcessedClip { get; }
    void Clear();
}
