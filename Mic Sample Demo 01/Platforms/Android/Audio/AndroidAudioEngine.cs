#if ANDROID
using Android.Media;
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Mic_Sample_Demo_01.Android.Audio;

public sealed class AndroidAudioEngine : IAudioEngine
{
    public AudioEngineConfig Config { get; }
    public AudioEngineCapabilities Capabilities { get; private set; }

    public event EventHandler<InferenceTick>? Tick;

    private AudioRecord? _rec;
    private CancellationTokenSource? _cts;
    private Task? _pumpTask;

    private readonly int _targetRate;
    private readonly int _windowSamples;
    private readonly int _hopSamples;

    private readonly object _captureLock = new();
    private readonly List<short> _recentPcm16 = new();
    private int _recentCapacitySamples;

    private int _actualChannels = 1;

    private readonly List<float> _ch0 = new();
    private readonly List<float> _ch1 = new();

    private int _debugTickCounter;

    public AndroidAudioEngine(AudioEngineConfig cfg)
    {
        Config = cfg;

        _targetRate = cfg.TargetSampleRateHz;

        _windowSamples = (int)Math.Round(_targetRate * cfg.WindowSeconds);
        _hopSamples = (int)Math.Round(_windowSamples * (1.0 - cfg.Overlap));
        if (_hopSamples <= 0) _hopSamples = _windowSamples;
        _recentCapacitySamples = _targetRate * Math.Max(cfg.RequestedChannels, 1) * 12;

        // Conservative initial capabilities; we’ll refine at runtime
        Capabilities = new AudioEngineCapabilities(
            SupportsCapture: true,
            SupportsTwoChannelCapture: true, // attemptable; runtime decides reality
            ChannelReality: ChannelReality.Unknown,
            SupportedSampleRatesHz: new[] { _targetRate, 48000 },
            SupportsDoa: false,
            SupportsLocalPreview: false,
            IsFallback: false,
            Priority: 100
);
    }

    public Task<PreviewClip?> GetLatestPreviewAsync(CancellationToken ct = default)
        => Task.FromResult<PreviewClip?>(null);

    public Task<RawCapturedAudioSample> CaptureRecentAudioAsync(TimeSpan duration, CancellationToken ct = default)
    {
        int channels = Math.Max(_actualChannels, 1);
        int targetFrames = (int)Math.Round(_targetRate * duration.TotalSeconds);
        int targetSamples = targetFrames * channels;

        short[] pcm16;
        lock (_captureLock)
        {
            if (_recentPcm16.Count == 0)
                throw new InvalidOperationException("No recent PCM audio is available yet.");

            int takeSamples = Math.Min(targetSamples, _recentPcm16.Count);
            pcm16 = _recentPcm16.GetRange(_recentPcm16.Count - takeSamples, takeSamples).ToArray();
        }

        float[] floats = new float[pcm16.Length];
        for (int i = 0; i < pcm16.Length; i++)
            floats[i] = pcm16[i] / 32768f;

        int actualFrames = floats.Length / channels;
        var actualDuration = TimeSpan.FromSeconds((double)actualFrames / _targetRate);

        return Task.FromResult(new RawCapturedAudioSample(
            InterleavedPcm: floats,
            SampleRate: _targetRate,
            ChannelCount: channels,
            BitsPerSample: 16,
            Duration: actualDuration,
            SourceProvider: nameof(AndroidAudioEngine)
        ));
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        if (_pumpTask != null) return;

        _ch0.Clear();
        _ch1.Clear();

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        // Try stereo if requested, otherwise mono.
        // If stereo init fails, fall back to mono (still proof-of-life).
        int requested = Math.Clamp(Config.RequestedChannels, 1, 2);

        if (requested >= 2 && TryCreateRecorder(_targetRate, ChannelIn.Stereo, out var stereoRec, out var stereoMinBytes))
        {
            _rec = stereoRec;
            _actualChannels = 2;
            _pumpTask = Task.Run(() => PumpLoopAsync(_cts.Token, stereoMinBytes, 2));
            return;
        }

        if (!TryCreateRecorder(_targetRate, ChannelIn.Mono, out var monoRec, out var monoMinBytes))
            throw new InvalidOperationException("AudioRecord could not be initialized (mono+stereo failed).");

        _rec = monoRec;
        _actualChannels = 1;

        // Update capabilities now that we know reality
        Capabilities = Capabilities with
        {
            SupportsTwoChannelCapture = (_actualChannels == 2),
            ChannelReality = ChannelReality.MonoOnly
        };

        _pumpTask = Task.Run(() => PumpLoopAsync(_cts.Token, monoMinBytes, 1));
        await Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (_pumpTask == null) return;

        try
        {
            _cts?.Cancel();
            if (_pumpTask != null) await _pumpTask.ConfigureAwait(false);
        }
        catch { /* ignore */ }

        try
        {
            if (_rec != null)
            {
                try { _rec.Stop(); } catch { }
                _rec.Release();
                _rec.Dispose();
            }
        }
        catch { /* ignore */ }

        _rec = null;

        _cts?.Dispose();
        _cts = null;
        _pumpTask = null;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private static bool TryCreateRecorder(int sampleRate, ChannelIn channelIn, out AudioRecord rec, out int minBytes)
    {
        rec = null!;
        minBytes = 0;

        try
        {
            var fmt = Encoding.Pcm16bit;
            minBytes = AudioRecord.GetMinBufferSize(sampleRate, channelIn, fmt);
            if (minBytes <= 0) return false;

            rec = new AudioRecord(AudioSource.Mic, sampleRate, channelIn, fmt, minBytes * 2);
            if (rec.State != State.Initialized)
            {
                rec.Release();
                rec.Dispose();
                return false;
            }

            return true;
        }
        catch
        {
            try { rec?.Release(); rec?.Dispose(); } catch { }
            return false;
        }
    }

    private async Task PumpLoopAsync(CancellationToken ct, int minBytes, int channels)
    {
        if (_rec is null) return;

        var sw = Stopwatch.StartNew();

        // Choose a buffer size that’s not tiny (avoid too many Read calls)
        int shortsPerRead = Math.Max(2048, (minBytes / 2));
        shortsPerRead = (shortsPerRead / channels) * channels; // align to frames

        var shortBuf = new short[shortsPerRead];

        _rec.StartRecording();

        while (!ct.IsCancellationRequested)
        {
            int n = _rec.Read(shortBuf, 0, shortBuf.Length);
            if (n <= 0)
            {
                await Task.Delay(5, ct);
                continue;
            }

            AppendRecentPcm16(shortBuf, n);
            AppendPcm16(shortBuf, n, channels);

            short[] pcmFrame = new short[n];
            Array.Copy(shortBuf, pcmFrame, n);

            _debugTickCounter++;
            if (_debugTickCounter % 20 == 0)
                Debug.WriteLine($"AndroidAudioEngine PCM frame: {pcmFrame.Length} samples, channels={channels}, rate={_targetRate}");
            // 2be replaced by logging.

            while (_ch0.Count >= _windowSamples && (channels == 1 || _ch1.Count >= _windowSamples))
            {
                EmitOneTick(sw, channels, minBytes, pcmFrame);
                ConsumeHop(channels);
            }
        }
    }

    private void AppendPcm16(short[] buf, int countShorts, int channels)
    {
        if (channels <= 1)
        {
            for (int i = 0; i < countShorts; i++)
                _ch0.Add(buf[i] / 32768f);

            // keep ch1 aligned if someone requested 2ch but we’re mono
            _ch1.Clear();
            return;
        }

        int frames = countShorts / channels;
        for (int i = 0; i < frames; i++)
        {
            float l = buf[i * channels + 0] / 32768f;
            float r = buf[i * channels + 1] / 32768f;
            _ch0.Add(l);
            _ch1.Add(r);
        }
    }

    private void ConsumeHop(int channels)
    {
        if (_ch0.Count >= _hopSamples) _ch0.RemoveRange(0, _hopSamples);
        if (channels == 2 && _ch1.Count >= _hopSamples) _ch1.RemoveRange(0, _hopSamples);
    }

    private void EmitOneTick(Stopwatch sw, int channels, int minBytes, short[] pcmFrame) //Leave stopwatch for stability, its not been used any longer.
    {
        // RMS + Peak (proof-of-life)
        double rms = Rms(_ch0, _windowSamples);
        double peak = Peak(_ch0, _windowSamples);

        // Channel reality quick check
        var reality = ChannelReality.MonoOnly;
        if (channels == 2)
        {
            double diff = RmsDiff(_ch0, _ch1, _windowSamples);
            reality = (diff < 1e-4) ? ChannelReality.StereoMixed : ChannelReality.TrueStereo;
        }

        Capabilities = Capabilities with { ChannelReality = reality };

        var diag = new AudioDiagnostics(
            ProviderName: nameof(AndroidAudioEngine),
            RequestedSampleRateHz: Config.TargetSampleRateHz,
            RequestedChannels: Config.RequestedChannels,
            ActualSampleRateHz: _targetRate,
            ActualChannels: channels,
            WindowSamples: _windowSamples,
            HopSamples: _hopSamples,
            PlatformBufferFrames: minBytes / (2 * channels), // bytes -> 16-bit samples -> frames
            ChannelReality: reality,
            ProcessingMs: 0,
            RmsLinear: rms,
            PeakLinear: peak,
            RmsDbfs: AudioMath.LinearToDbfs(rms),
            PeakDbfs: AudioMath.LinearToDbfs(peak),
            IsFallbackMode: false
);

        var tick = new InferenceTick(
            TimestampMs: DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Doa: null,
            Features: new[] { (float)rms, (float)peak },
            Diagnostics: diag,
            Pcm16: pcmFrame
        );

        Tick?.Invoke(this, tick);
    }

    private static double Rms(List<float> x, int n)
    {
        double acc = 0;
        int count = Math.Min(n, x.Count);
        for (int i = 0; i < count; i++) acc += x[i] * x[i];
        return Math.Sqrt(acc / Math.Max(1, count));
    }

    private static double Peak(List<float> x, int n)
    {
        double p = 0;
        int count = Math.Min(n, x.Count);
        for (int i = 0; i < count; i++)
        {
            var a = Math.Abs(x[i]);
            if (a > p) p = a;
        }
        return p;
    }

    private static double RmsDiff(List<float> a, List<float> b, int n)
    {
        double acc = 0;
        int count = Math.Min(n, Math.Min(a.Count, b.Count));
        for (int i = 0; i < count; i++)
        {
            double d = a[i] - b[i];
            acc += d * d;
        }
        return Math.Sqrt(acc / Math.Max(1, count));
    }

    private void AppendRecentPcm16(short[] buf, int countShorts)
    {
        lock (_captureLock)
        {
            for (int i = 0; i < countShorts; i++)
                _recentPcm16.Add(buf[i]);

            int overflow = _recentPcm16.Count - _recentCapacitySamples;
            if (overflow > 0)
                _recentPcm16.RemoveRange(0, overflow);
        }
    }
}
#endif
