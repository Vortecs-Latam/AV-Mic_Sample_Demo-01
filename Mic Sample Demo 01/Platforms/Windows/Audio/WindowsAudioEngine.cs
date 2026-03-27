#if WINDOWS
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Models;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.MediaProperties;
using WinRT;
using WinAudio = global::Windows.Media.Audio;
using WinMedia = global::Windows.Media;
using WinRender = global::Windows.Media.Render;


namespace Mic_Sample_Demo_01.Platforms.Windows.Audio;

public sealed class WindowsAudioEngine : IAudioEngine
{
    public AudioEngineConfig Config { get; }
    public AudioEngineCapabilities Capabilities { get; private set; }

    public event EventHandler<InferenceTick>? Tick;

    private WinAudio.AudioGraph? _graph;
    private WinAudio.AudioDeviceInputNode? _input;
    private WinAudio.AudioFrameOutputNode? _frameOutput;

    private CancellationTokenSource? _cts;
    private Task? _pumpTask;

    // Windowing
    private readonly int _targetRate;
    private readonly int _requestedChannels;
    private readonly int _windowSamples;
    private readonly int _hopSamples;

    private readonly List<float> _ch0 = new();
    private readonly List<float> _ch1 = new();

    public WindowsAudioEngine(AudioEngineConfig cfg)
    {
        Config = cfg;

        _targetRate = cfg.TargetSampleRateHz;
        _requestedChannels = Math.Clamp(cfg.RequestedChannels, 1, 2);

        _windowSamples = (int)Math.Round(_targetRate * cfg.WindowSeconds);
        _hopSamples = (int)Math.Round(_windowSamples * (1.0 - cfg.Overlap));
        if (_hopSamples <= 0) _hopSamples = _windowSamples;

        // Conservative capabilities for v1: capture yes, DOA no (we’ll add later).
        Capabilities = new AudioEngineCapabilities(
            SupportsCapture: true,
            SupportsTwoChannelCapture: _requestedChannels == 2,
            ChannelReality: ChannelReality.Unknown,
            SupportedSampleRatesHz: new[] { _targetRate, 48000 },
            SupportsDoa: false,
            SupportsLocalPreview: false,
            IsFallback: false,
            Priority: 100
        );
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        if (_pumpTask != null) return;

        _ch0.Clear();
        _ch1.Clear();

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        // Create graph
        var settings = new WinAudio.AudioGraphSettings(WinRender.AudioRenderCategory.Other)
        {
            QuantumSizeSelectionMode = WinAudio.QuantumSizeSelectionMode.SystemDefault
        };

        var graphResult = await WinAudio.AudioGraph.CreateAsync(settings).AsTask(ct);
        if (graphResult.Status != WinAudio.AudioGraphCreationStatus.Success)
            throw new InvalidOperationException($"AudioGraph.CreateAsync failed: {graphResult.Status}");

        _graph = graphResult.Graph;

        // Request float32 at target rate + channels (OS may adapt)
        var props = AudioEncodingProperties.CreatePcm((uint)_targetRate, (uint)_requestedChannels, 32);
        props.Subtype = MediaEncodingSubtypes.Float;

        var inputResult = await _graph.CreateDeviceInputNodeAsync(
            WinMedia.Capture.MediaCategory.Speech,
            props
        ).AsTask(ct);

        if (inputResult.Status != WinAudio.AudioDeviceNodeCreationStatus.Success)
            throw new InvalidOperationException($"CreateDeviceInputNodeAsync failed: {inputResult.Status}");

        _input = inputResult.DeviceInputNode;

        _frameOutput = _graph.CreateFrameOutputNode(props);
        _input.AddOutgoingConnection(_frameOutput);

        _frameOutput.Start();
        _graph.Start();

        _pumpTask = Task.Run(() => PumpLoopAsync(_cts.Token));
    }

    public async Task StopAsync(CancellationToken ct = default)
    {
        if (_pumpTask == null) return;

        try
        {
            _cts?.Cancel();
            if (_pumpTask != null) await _pumpTask;
        }
        catch { /* ignore */ }

        _frameOutput?.Stop();

        _input?.Dispose();
        _frameOutput?.Dispose();
        _graph?.Dispose();

        _input = null;
        _frameOutput = null;
        _graph = null;

        _cts?.Dispose();
        _cts = null;
        _pumpTask = null;
    }

    public Task<RawCapturedAudioSample> CaptureRecentAudioAsync(TimeSpan duration, CancellationToken ct = default)
    {
        throw new NotSupportedException("CaptureRecentAudioAsync is not implemented for this engine yet.");
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    public Task<PreviewClip?> GetLatestPreviewAsync(CancellationToken ct = default)
        => Task.FromResult<PreviewClip?>(null); // not in this milestone

    private async Task PumpLoopAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();

        while (!ct.IsCancellationRequested)
        {
            if (_frameOutput is null)
            {
                await Task.Delay(10, ct);
                continue;
            }

            try
            {
                var frame = _frameOutput.GetFrame();
                if (frame is null)
                {
                    await Task.Delay(5, ct);
                    continue;
                }

                if (!AudioFrameReader.TryReadFloatInterleaved(frame, out var samples))
                    continue;

                AppendSamples(samples, _requestedChannels);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("PumpLoopAsync exception: " + ex);
                await Task.Delay(50, ct);
                continue;
            }
                        
            while (_ch0.Count >= _windowSamples && (_requestedChannels == 1 || _ch1.Count >= _windowSamples))
            {
                EmitOneTick(sw);
                ConsumeHop();
            }

            await Task.Delay(1, ct);
        }
    }

    private void AppendSamples(float[] interleaved, int channels)
    {
        if (channels <= 1)
        {
            _ch0.AddRange(interleaved);
            if (_requestedChannels == 2) _ch1.AddRange(interleaved);
            return;
        }

        int frames = interleaved.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            float l = interleaved[i * channels + 0];
            float r = interleaved[i * channels + 1];
            _ch0.Add(l);
            if (_requestedChannels == 2) _ch1.Add(r);
        }
    }

    private void ConsumeHop()
    {
        if (_ch0.Count >= _hopSamples) _ch0.RemoveRange(0, _hopSamples);
        if (_requestedChannels == 2 && _ch1.Count >= _hopSamples) _ch1.RemoveRange(0, _hopSamples);
    }

    private void EmitOneTick(Stopwatch sw)
    {
        var t0 = sw.Elapsed.TotalMilliseconds;

        // RMS + Peak (proof-of-life)
        double rms = Rms(_ch0, _windowSamples);
        double peak = Peak(_ch0, _windowSamples);

        // Channel reality quick check (only if 2ch)
        var reality = ChannelReality.MonoOnly;
        if (_requestedChannels == 2)
        {
            // If channels are basically identical, treat as StereoMixed.
            double diff = RmsDiff(_ch0, _ch1, _windowSamples);
            reality = (diff < 1e-4) ? ChannelReality.StereoMixed : ChannelReality.TrueStereo;
        }

        Capabilities = Capabilities with { ChannelReality = reality };

        var diag = new AudioDiagnostics(
            ProviderName: nameof(WindowsAudioEngine),
            RequestedSampleRateHz: Config.TargetSampleRateHz,
            RequestedChannels: Config.RequestedChannels,
            ActualSampleRateHz: _targetRate,
            ActualChannels: _requestedChannels,
            WindowSamples: _windowSamples,
            HopSamples: _hopSamples,
            PlatformBufferFrames: 0,
            ChannelReality: reality,
            ProcessingMs: 0,  // we’re not doing FFT/DOA yet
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
            Pcm16: null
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
}

internal static class AudioFrameReader
{
    [ComImport]
    [Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private unsafe interface IMemoryBufferByteAccess
    {
        void GetBuffer(out byte* buffer, out uint capacity);
    }

    public static unsafe bool TryReadFloatInterleaved(WinMedia.AudioFrame frame, out float[] samples)
    {
        samples = Array.Empty<float>();

        using var buffer = frame.LockBuffer(WinMedia.AudioBufferAccessMode.Read);
        using var reference = buffer.CreateReference();
        if (reference is null) return false;

        byte* data;
        uint capacity;
        //((IMemoryBufferByteAccess)reference).GetBuffer(out data, out capacity);
        var access = reference.As<IMemoryBufferByteAccess>();
        access.GetBuffer(out data, out capacity);

        if (capacity < 4) return false;

        int floatCount = (int)(capacity / 4);
        if (floatCount <= 0) return false;

        samples = new float[floatCount];
        Marshal.Copy((IntPtr)data, samples, 0, floatCount);
        return true;
    }
}
#endif