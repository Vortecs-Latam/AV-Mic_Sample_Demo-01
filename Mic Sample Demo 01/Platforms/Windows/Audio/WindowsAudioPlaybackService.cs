using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;


namespace Mic_Sample_Demo_01.Platforms.Windows.Audio;
public sealed class WindowsAudioPlaybackService : IAudioPlaybackService
{
    // TODO: Implement real Windows audio playback.
    // Temporary stub so DI can construct MainPage on Windows.

    public Task PlayFileAsync(string filePath, CancellationToken ct = default)
    {
        // TODO: Play WAV/sample file on Windows.
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        // TODO: Stop Windows playback.
        return Task.CompletedTask;
    }
}
