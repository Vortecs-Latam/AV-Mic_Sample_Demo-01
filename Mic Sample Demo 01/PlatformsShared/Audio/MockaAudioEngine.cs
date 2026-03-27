using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Mic_Sample_Demo_01.PlatformsShared.Audio;
public sealed class MockAudioEngine : IAudioEngine
{
    private readonly Stopwatch _sw = new();
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public AudioEngineConfig Config { get; }
    public AudioEngineCapabilities Capabilities { get; }

    public event EventHandler<InferenceTick>? Tick;

    public MockAudioEngine(AudioEngineConfig cfg)
    {
        Config = cfg;
        Capabilities = new AudioEngineCapabilities(
            SupportsCapture: true,
            SupportsTwoChannelCapture: true,
            ChannelReality: ChannelReality.TrueStereo,
            SupportedSampleRatesHz: new[] { cfg.TargetSampleRateHz, 48000 },
            SupportsDoa: cfg.Level != ProcessingLevel.FeaturesOnly,
            SupportsLocalPreview: cfg.Mode == AudioRunMode.DemoWithLocalPreview,
            IsFallback: true,
            Priority: -1000
        );
    }

    public Task StartAsync(CancellationToken ct = default)
    {
        if (_loop != null) return Task.CompletedTask;

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _sw.Restart();

        // Emit at 2 Hz (matches 1s window with 50% overlap)
        _loop = Task.Run(async () =>
        {
            var rnd = new Random();
            while (!_cts!.IsCancellationRequested)
            {
                var t = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                // Fake DOA sweep
                var az = (Math.Sin(_sw.Elapsed.TotalSeconds) * 90.0);
                var unc = 10 + 5 * Math.Abs(Math.Cos(_sw.Elapsed.TotalSeconds));

                // Fake features
                var feats = new float[16];
                for (int i = 0; i < feats.Length; i++) feats[i] = (float)rnd.NextDouble();

                var diag = new AudioDiagnostics(
    ProviderName: nameof(MockAudioEngine),
    RequestedSampleRateHz: Config.TargetSampleRateHz,
    RequestedChannels: Config.RequestedChannels,
    ActualSampleRateHz: Config.TargetSampleRateHz,
    ActualChannels: Config.RequestedChannels,
    WindowSamples: (int)Math.Round(Config.TargetSampleRateHz * Config.WindowSeconds),
    HopSamples: Math.Max(
        1,
        (int)Math.Round(Config.TargetSampleRateHz * Config.WindowSeconds * (1.0 - Config.Overlap))
    ),
    PlatformBufferFrames: 0,
    ChannelReality: ChannelReality.TrueStereo,
    ProcessingMs: 2.5,
    RmsLinear: 0.02,
    PeakLinear: 0.08,
    RmsDbfs: AudioMath.LinearToDbfs(0.02),
    PeakDbfs: AudioMath.LinearToDbfs(0.08),
    IsFallbackMode: true
);

                var doa = (Config.Level == ProcessingLevel.FeaturesOnly)
                    ? null
                    : new DoaEstimate(az, unc);

                Tick?.Invoke(this, new InferenceTick(t, doa, feats, diag, null));

                await Task.Delay(500, _cts.Token);
            }
        }, _cts.Token);

        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (_cts is null) return;

        _cts.Cancel();
        if (_loop != null)
        {
            try { await _loop; } catch { /* ignore */ }
        }

        _loop = null;
        _cts.Dispose();
        _cts = null;
    }

    public Task<PreviewClip?> GetLatestPreviewAsync(CancellationToken ct = default)
        => Task.FromResult<PreviewClip?>(null);

    public Task<RawCapturedAudioSample> CaptureRecentAudioAsync(TimeSpan duration, CancellationToken ct = default)
    {
        throw new NotSupportedException("CaptureRecentAudioAsync is not implemented for this engine yet.");
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }
}
