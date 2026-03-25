using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Services;

public sealed class AudioSessionService
{
    private readonly ILogger<AudioSessionService> _log;
    private EventHandler<InferenceTick>? _tickHandler;
    private int _tickCount;

    private readonly AudioEngineFactory _factory;

    public IAudioEngine? Engine { get; private set; }

    public AudioSessionService(AudioEngineFactory factory, ILogger<AudioSessionService> log)
    {
        _factory = factory;
        _log = log;
    }

    public async Task StartAsync(AudioEngineConfig cfg, Action<InferenceTick> onTick, CancellationToken ct = default)
    {
        _log.LogInformation(
            "Audio session start requested. RequestedSampleRateHz={RequestedSampleRateHz}, RequestedChannels={RequestedChannels}, Mode={Mode}, Level={Level}",
            cfg.TargetSampleRateHz,
            cfg.RequestedChannels,
            cfg.Mode,
            cfg.Level);

        await StopAsync(ct);

        Engine = await _factory.CreateBestAsync(cfg, ct);

        _tickCount = 0;
        _tickHandler = (_, tick) =>
        {
            _tickCount++;

            if ((_tickCount % 25) == 0)
            {
                _log.LogDebug(
                    "Audio tick #{TickCount}: Provider={ProviderName}, ActualSampleRateHz={ActualSampleRateHz}, ActualChannels={ActualChannels}, RmsLinear={RmsLinear:F4}, PeakLinear={PeakLinear:F4}, RmsDbfs={RmsDbfs:F1}, PeakDbfs={PeakDbfs:F1}",
                    _tickCount,
                    tick.Diagnostics.ProviderName,
                    tick.Diagnostics.ActualSampleRateHz,
                    tick.Diagnostics.ActualChannels,
                    tick.Diagnostics.RmsLinear,
                    tick.Diagnostics.PeakLinear,
                    tick.Diagnostics.RmsDbfs,
                    tick.Diagnostics.PeakDbfs);
            }

            onTick(tick);
        };

        Engine.Tick += _tickHandler;

        await Engine.StartAsync(ct);

        _log.LogInformation("Audio session started. Engine={EngineType}", Engine.GetType().Name);
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (Engine is null) return;

        _log.LogInformation("Audio session stop requested. Engine={EngineType}", Engine.GetType().Name);

        if (_tickHandler is not null)
        {
            Engine.Tick -= _tickHandler;
            _tickHandler = null;
        }

        await Engine.StopAsync(ct);
        await Engine.DisposeAsync();

        _log.LogInformation("Audio session stopped.");

        Engine = null;
    }

    public async Task<RawCapturedAudioSample> CaptureSampleAsync(TimeSpan duration, CancellationToken ct = default)
    {
        if (Engine is null)
            throw new InvalidOperationException("Audio engine is not initialized. Start the session first.");

        var samples = new List<float>();
        int sampleRate = 16000;
        int channelCount = 1;

        EventHandler<InferenceTick>? handler = null;
        handler = (_, tick) =>
        {
            if (tick.Pcm16 is { Length: > 0 })
            {
                for (int i = 0; i < tick.Pcm16.Length; i++)
                {
                    samples.Add(tick.Pcm16[i] / 32768f);
                }
            }

            sampleRate = tick.Diagnostics.ActualSampleRateHz > 0
                ? tick.Diagnostics.ActualSampleRateHz
                : sampleRate;

            channelCount = tick.Diagnostics.ActualChannels > 0
                ? tick.Diagnostics.ActualChannels
                : channelCount;
        };

        Engine.Tick += handler;

        try
        {
            await Task.Delay(duration, ct);
        }
        finally
        {
            Engine.Tick -= handler;
        }

        if (samples.Count == 0)
            throw new InvalidOperationException("No PCM samples were captured during the requested interval.");

        int expectedMinFrames = (int)(sampleRate * duration.TotalSeconds * 0.98);
        int actualFrames = samples.Count / Math.Max(channelCount, 1);

        if (actualFrames < expectedMinFrames)
        {
            throw new InvalidOperationException(
                $"Captured audio too short. Expected about {expectedMinFrames} frames, got {actualFrames}.");
        }

        var frameCount = samples.Count / Math.Max(channelCount, 1);
        var actualDuration = TimeSpan.FromSeconds((double)frameCount / Math.Max(sampleRate, 1));

        _log.LogInformation(
            "Raw capture completed. RequestedMs={RequestedMs}, ActualMs={ActualMs}, Samples={Samples}, SampleRate={SampleRate}, Channels={Channels}, Provider={Provider}",
            duration.TotalMilliseconds,
            actualDuration.TotalMilliseconds,
            samples.Count,
            sampleRate,
            channelCount,
            Engine.GetType().Name);

        return new RawCapturedAudioSample(
            InterleavedPcm: samples.ToArray(),
            SampleRate: sampleRate,
            ChannelCount: channelCount,
            BitsPerSample: 16,
            Duration: actualDuration,
            SourceProvider: Engine.GetType().Name
        );
    }

}
