using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio;

public interface IAudioEngine : IAsyncDisposable
{
    AudioEngineConfig Config { get; }
    AudioEngineCapabilities Capabilities { get; }

    event EventHandler<InferenceTick>? Tick;

    Task StartAsync(CancellationToken ct = default);
    Task StopAsync(CancellationToken ct = default);

    // Optional: for demo playback (local-only)
    Task<PreviewClip?> GetLatestPreviewAsync(CancellationToken ct = default);
}
