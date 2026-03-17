#if WINDOWS
using System;
using System.Threading;
using System.Threading.Tasks;
using Mic_Sample_Demo_01.Core.Audio;
using Windows.Media.Audio;
using Windows.Media.Render;

namespace Mic_Sample_Demo_01.Platforms.Windows.Audio;

public sealed class WindowsAudioEngineProvider : IAudioEngineProvider
{
    public string Name => "WindowsAudioEngine (LIVE MIC via AudioGraph)";

    public async Task<AudioEngineCapabilities> ProbeAsync(CancellationToken ct = default)
    {
        try
        {
            // Minimal "can AudioGraph initialize" probe.
            var settings = new AudioGraphSettings(AudioRenderCategory.Other)
            {
                QuantumSizeSelectionMode = QuantumSizeSelectionMode.SystemDefault
            };

            var result = await AudioGraph.CreateAsync(settings).AsTask(ct);
            if (result.Status != AudioGraphCreationStatus.Success)
                return NotAvailable();

            result.Graph.Dispose();

            // We *assume* we can attempt stereo, but we'll detect reality at runtime.
            return new AudioEngineCapabilities(
                SupportsCapture: true,
                SupportsTwoChannelCapture: true,
                ChannelReality: ChannelReality.Unknown,
                SupportedSampleRatesHz: new[] { 16000, 48000 },
                SupportsDoa: false,
                SupportsLocalPreview: false
            );
        }
        catch
        {
            return NotAvailable();
        }

        static AudioEngineCapabilities NotAvailable() => new(
            SupportsCapture: false,
            SupportsTwoChannelCapture: false,
            ChannelReality: ChannelReality.Unknown,
            SupportedSampleRatesHz: Array.Empty<int>(),
            SupportsDoa: false,
            SupportsLocalPreview: false
        );
    }

    public Task<IAudioEngine> CreateAsync(AudioEngineConfig cfg, CancellationToken ct = default)
    {
        IAudioEngine engine = new WindowsAudioEngine(cfg);
        return Task.FromResult(engine);
    }
}
#endif