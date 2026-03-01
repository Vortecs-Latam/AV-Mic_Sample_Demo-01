#if WINDOWS
using System;
using System.Threading.Tasks;
using Mic_Sample_Demo_01.Core.Audio;

namespace Mic_Sample_Demo_01.Platforms.Windows.Audio;

public sealed class WindowsAudioEngineProvider : IAudioEngineProvider
{
    public string Name => "WindowsAudioEngine (MIC via AudioGraph)";

    public async Task<AudioEngineCapabilities> ProbeAsync()
    {
        // If we can create an engine and init the graph, we can capture.
        try
        {
            var engine = new WindowsAudioEngine();
            await engine.ProbeAsync();
            return new AudioEngineCapabilities(
                CanCapture: true,
                CanDoa: false,               // 2do: GCC-PHAT later
                CanPreview: false,           // 2do: Optional later
                ChannelReality: ChannelReality.Unknown
            );
        }
        catch
        {
            return new AudioEngineCapabilities(
                CanCapture: false,
                CanDoa: false,
                CanPreview: false,
                ChannelReality: ChannelReality.Unknown
            );
        }
    }

    public Task<IAudioEngine> CreateAsync(AudioEngineConfig cfg)
    {
        IAudioEngine engine = new WindowsAudioEngine();
        return Task.FromResult(engine);
    }
}
#endif
