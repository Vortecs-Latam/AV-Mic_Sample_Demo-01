using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio;

public interface IAudioEngineProvider
{
    string Name { get; }
    Task<AudioEngineCapabilities> ProbeAsync(CancellationToken ct = default);
    Task<IAudioEngine> CreateAsync(AudioEngineConfig cfg, CancellationToken ct = default);
}
