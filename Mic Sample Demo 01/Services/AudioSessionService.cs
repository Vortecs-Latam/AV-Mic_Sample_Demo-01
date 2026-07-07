using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Services;

public sealed class AudioSessionService
{
    private const double MinimumAcceptableCaptureRatio = 0.95;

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
        if (Engine is null)
            return;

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

        var captured = await Engine.CaptureRecentAudioAsync(duration, ct);

        if (captured.InterleavedPcm is null || captured.InterleavedPcm.Length == 0)
            throw new InvalidOperationException("Captured audio is empty.");

        if (captured.SampleRate <= 0)
            throw new InvalidOperationException("Captured audio sample rate is invalid.");

        if (captured.ChannelCount <= 0)
            throw new InvalidOperationException("Captured audio channel count is invalid.");

        int expectedFrames = (int)Math.Round(
            captured.SampleRate * duration.TotalSeconds,
            MidpointRounding.AwayFromZero);

        int minimumAcceptableFrames = (int)Math.Floor(expectedFrames * MinimumAcceptableCaptureRatio);
        int actualFrames = captured.InterleavedPcm.Length / captured.ChannelCount;

        if (actualFrames < minimumAcceptableFrames)
        {
            throw new InvalidOperationException(
                $"Captured audio too short. Expected about {expectedFrames} frames, got {actualFrames}.");
        }

        var normalized = EnsureExactFrameCount(captured, expectedFrames);

        _log.LogInformation(
            "Raw capture completed. RequestedMs={RequestedMs}, ActualMs={ActualMs}, Frames={Frames}, ExpectedFrames={ExpectedFrames}, Samples={Samples}, SampleRate={SampleRate}, Channels={Channels}, Provider={Provider}",
            duration.TotalMilliseconds,
            normalized.Duration.TotalMilliseconds,
            normalized.InterleavedPcm.Length / normalized.ChannelCount,
            expectedFrames,
            normalized.InterleavedPcm.Length,
            normalized.SampleRate,
            normalized.ChannelCount,
            normalized.SourceProvider);

        return normalized;
    }

    private RawCapturedAudioSample EnsureExactFrameCount(RawCapturedAudioSample captured, int expectedFrames)
    {
        int expectedSamples = expectedFrames * captured.ChannelCount;

        if (captured.InterleavedPcm.Length == expectedSamples)
            return captured;

        if (captured.InterleavedPcm.Length > expectedSamples)
        {
            var trimmed = new float[expectedSamples];
            Array.Copy(captured.InterleavedPcm, trimmed, expectedSamples);

            return captured with
            {
                InterleavedPcm = trimmed,
                Duration = TimeSpan.FromSeconds((double)expectedFrames / captured.SampleRate),
                SourceProvider = AppendCaptureNormalization(captured.SourceProvider, "trimmed")
            };
        }

        var padded = new float[expectedSamples];
        Array.Copy(captured.InterleavedPcm, padded, captured.InterleavedPcm.Length);

        int actualFrames = captured.InterleavedPcm.Length / captured.ChannelCount;
        int paddedFrames = expectedFrames - actualFrames;

        _log.LogInformation(
            "Captured audio padded with silence. ActualFrames={ActualFrames}, ExpectedFrames={ExpectedFrames}, PaddedFrames={PaddedFrames}",
            actualFrames,
            expectedFrames,
            paddedFrames);

        return captured with
        {
            InterleavedPcm = padded,
            Duration = TimeSpan.FromSeconds((double)expectedFrames / captured.SampleRate),
            SourceProvider = AppendCaptureNormalization(captured.SourceProvider, $"padded_zero_frames={paddedFrames}")
        };
    }

    private static string AppendCaptureNormalization(string sourceProvider, string normalization)
    {
        if (string.IsNullOrWhiteSpace(sourceProvider))
            return $"unknown | CaptureNormalization={normalization}";

        return $"{sourceProvider} | CaptureNormalization={normalization}";
    }
}