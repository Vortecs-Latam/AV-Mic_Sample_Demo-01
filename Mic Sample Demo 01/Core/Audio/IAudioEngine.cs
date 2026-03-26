using Mic_Sample_Demo_01.Core.Audio.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using System;
using System.Collections.Generic;
using System.Text;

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

    Task<RawCapturedAudioSample> CaptureRecentAudioAsync(TimeSpan duration, CancellationToken ct = default);
}
