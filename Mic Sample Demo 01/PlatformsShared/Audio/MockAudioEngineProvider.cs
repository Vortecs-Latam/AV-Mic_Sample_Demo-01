using System;
using System.Threading;
using System.Threading.Tasks;
using Mic_Sample_Demo_01.Core.Audio;

namespace Mic_Sample_Demo_01.PlatformsShared.Audio;

public sealed class MockAudioEngineProvider : IAudioEngineProvider
{
    public string Name => "MockAudioEngine";

    public Task<AudioEngineCapabilities> ProbeAsync(CancellationToken ct = default)
        => Task.FromResult(new AudioEngineCapabilities(
            SupportsCapture: true,
            SupportsTwoChannelCapture: true,
            ChannelReality: ChannelReality.TrueStereo,
            SupportedSampleRatesHz: new[] { 16000, 48000 },
            SupportsDoa: true,
            SupportsLocalPreview: true,
            IsFallback: true,
            Priority: -1000
        ));

    public Task<IAudioEngine> CreateAsync(AudioEngineConfig cfg, CancellationToken ct = default)
        => Task.FromResult<IAudioEngine>(new MockAudioEngine(cfg));
}