using System;
using System.Collections.Generic;
using System.Text;
using Mic_Sample_Demo_01.Core.Audio;

namespace Mic_Sample_Demo_01.Services;

public sealed class AudioSessionService
{
    private readonly AudioEngineFactory _factory;

    public IAudioEngine? Engine { get; private set; }

    public AudioSessionService(AudioEngineFactory factory)
        => _factory = factory;

    public async Task StartAsync(AudioEngineConfig cfg, Action<InferenceTick> onTick, CancellationToken ct = default)
    {
        await StopAsync(ct);

        Engine = await _factory.CreateBestAsync(cfg, ct);
        Engine.Tick += (_, tick) => onTick(tick);

        await Engine.StartAsync(ct);
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (Engine is null) return;

        await Engine.StopAsync(ct);
        await Engine.DisposeAsync();
        Engine = null;
    }
}
