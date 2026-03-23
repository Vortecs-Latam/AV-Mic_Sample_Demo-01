using System;
using System.Collections.Generic;
using System.Text;
using Mic_Sample_Demo_01.Core.Audio.Models;

namespace Mic_Sample_Demo_01.Core.Audio;

public interface IAudioEngine : IAsyncDisposable
{
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    AudioEngineConfig Config { get; }
    AudioEngineCapabilities Capabilities { get; }

    event EventHandler<InferenceTick>? Tick;

    // Optional: for demo playback (local-only)
    Task<PreviewClip?> GetLatestPreviewAsync(CancellationToken ct = default);
}
