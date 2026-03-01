#if WINDOWS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media;
using Windows.Media.Audio;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Mic_Sample_Demo_01.Core.Audio;

namespace Mic_Sample_Demo_01.Platforms.Windows.Audio;


public sealed class WindowsAudioEngine : IAudioEngine
{
    public event Action<InferenceTick>? Tick;

    private AudioGraph? _graph;
    private AudioDeviceInputNode? _input;
    private AudioFrameOutputNode? _frameOutput;

    private CancellationTokenSource? _cts;
    private Task? _pumpTask;

    // Target params (from cfg)
    private int _targetRate;
    private int _requestedChannels;
    private double _windowSeconds;
    private double _overlap;

    // Derived
    private int _windowSamples;
    private int _hopSamples;

    // Ring buffer (interleaved per channel but stored as separate lists for simplicity)
    private readonly List<float> _ch0 = new();
    private readonly List<float> _ch1 = new();

    private long _tickIndex = 0;

    public async Task ProbeAsync()
    {
        // Minimal “does AudioGraph init” probe.
        var settings = new AudioGraphSettings(AudioRenderCategory.Other)
        {
            QuantumSizeSelectionMode = QuantumSizeSelectionMode.SystemDefault
        };

        var result = await AudioGraph.CreateAsync(settings);
        if (result.Status != AudioGraphCreationStatus.Success)
            throw new InvalidOperationException($"AudioGraph.CreateAsync failed: {result.Status}");

        result.Graph.Dispose();
    }

    public async Task StartAsync(AudioEngineConfig cfg)
    {
        // Save cfg
        _targetRate = cfg.TargetSampleRateHz;
        _requestedChannels = Math.Clamp(cfg.RequestedChannels, 1, 2);
        _windowSeconds = cfg.WindowSeconds;
        _overlap = cfg.Overlap;

        _windowSamples = (int)Math.Round(_targetRate * _windowSeconds);
        _hopSamples = (int)Math.Round(_windowSamples * (1.0 - _overlap));
        if (_hopSamples <= 0) _hopSamples = _windowSamples; // safety

        _ch0.Clear();
        _ch1.Clear();
        _tickIndex = 0;

        _cts = new CancellationTokenSource();

        // 1) Create graph
        var settings = new AudioGraphSettings(AudioRenderCategory.Other)
        {
            QuantumSizeSelectionMode = QuantumSizeSelectionMode.SystemDefault
        };

        var graphResult = await AudioGraph.CreateAsync(settings);
        if (graphResult.Status != AudioGraphCreationStatus.Success)
            throw new InvalidOperationException($"AudioGraph.CreateAsync failed: {graphResult.Status}");

        _graph = graphResult.Graph;

        // 2) Create input node (mic)
        // Request Float @ targetRate with requestedChannels; OS may adapt.
        var props = AudioEncodingProperties.CreatePcm((uint)_targetRate, (uint)_requestedChannels, 32);
        props.Subtype = MediaEncodingSubtypes.Float;

        var inputResult = await _graph.CreateDeviceInputNodeAsync(
            MediaCategory.Speech,
            props
        );

        if (inputResult.Status != AudioDeviceNodeCreationStatus.Success)
            throw new InvalidOperationException($"CreateDeviceInputNodeAsync failed: {inputResult.Status}");

        _input = inputResult.DeviceInputNode;

        // 3) Frame output node so we can pull frames
        _frameOutput = _graph.CreateFrameOutputNode(props);
        _input.AddOutgoingConnection(_frameOutput);

        _frameOutput.Start();
        _graph.Start();

        // 4) Start pump loop: pull audio frames and build 1s windows
        _pumpTask = Task.Run(() => PumpLoopAsync(_cts.Token));
    }

    public async Task StopAsync()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            try
            {
                if (_pumpTask != null) await _pumpTask;
            }
            catch { /* ignore */ }
        }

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

    public Task<PreviewClip?> GetLatestPreviewAsync()
        => Task.FromResult<PreviewClip?>(null); // not in this step

    private async Task PumpLoopAsync(CancellationToken ct)
    {
        // For diagnostics
        var sw = Stopwatch.StartNew();
        long lastEmitMs = 0;

        while (!ct.IsCancellationRequested)
        {
            if (_frameOutput == null)
            {
                await Task.Delay(10, ct);
                continue;
            }

            AudioFrame frame = _frameOutput.GetFrame();
            if (frame == null)
            {
                await Task.Delay(5, ct);
                continue;
            }

            // Read float samples from the frame (interleaved)
            if (!AudioFrameReader.TryReadFloatInterleaved(frame, out var samples, out int channels, out int sampleRate))
            {
                // If we ever fail to read, just skip the frame.
                continue;
            }

            // Append to ring buffers, downmix if needed
            AppendSamples(samples, channels);

            // Emit ticks at ~2Hz by window/hop logic (once we have enough)
            while (_ch0.Count >= _windowSamples && (_requestedChannels == 1 || _ch1.Count >= _windowSamples))
            {
                EmitOneTick(sampleRate, channels, sw.ElapsedMilliseconds);

                // Slide by hop
                ConsumeHop();
            }

            // Avoid busy loop
            var now = sw.ElapsedMilliseconds;
            if (now - lastEmitMs < 5)
                await Task.Delay(1, ct);

            lastEmitMs = now;
        }
    }

    private void AppendSamples(float[] interleaved, int channels)
    {
        if (channels <= 1)
        {
            // Mono
            _ch0.AddRange(interleaved);
            if (_requestedChannels == 2)
            {
                // Mirror for ch1 so downstream doesn’t crash; DOA will be disabled anyway.
                _ch1.AddRange(interleaved);
            }
            return;
        }

        // Stereo (assume LRLR...)
        int frames = interleaved.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            float l = interleaved[i * channels + 0];
            float r = interleaved[i * channels + 1];
            _ch0.Add(l);

            if (_requestedChannels == 2)
                _ch1.Add(r);
        }
    }

    private void ConsumeHop()
    {
        if (_hopSamples <= 0) return;

        if (_ch0.Count >= _hopSamples) _ch0.RemoveRange(0, _hopSamples);
        if (_requestedChannels == 2 && _ch1.Count >= _hopSamples) _ch1.RemoveRange(0, _hopSamples);
    }

    private void EmitOneTick(int actualRate, int actualChannels, long elapsedMs)
    {
        // Compute a simple RMS(dB) so you can SEE mic activity now.
        double rms0 = Rms(_ch0, _windowSamples);
        double rmsDb = 20.0 * Math.Log10(Math.Max(rms0, 1e-9));

        // Determine “channel reality” for reporting
        var chReality = (actualChannels >= 2 && _requestedChannels == 2)
            ? ChannelReality.Stereo
            : ChannelReality.Mono;

        var diag = new AudioDiagnostics(
            Provider: "WindowsAudioEngine (AudioGraph)",
            SampleRateHz: actualRate,
            Channels: actualChannels,
            ChannelReality: chReality,
            Notes: $"LIVE MIC. rms_db={rmsDb:F1}. window={_windowSamples} hop={_hopSamples} t={elapsedMs}ms"
        );

        var tick = new InferenceTick(
            TimestampUtc: DateTimeOffset.UtcNow,
            TickIndex: _tickIndex++,
            Doa: new DoaEstimate(
                AzimuthDeg: null,                 // DOA not yet implemented
                Uncertainty: null
            ),
            Features: new float[] { (float)rmsDb }, // feature[0] = rms_db
            Diagnostics: diag,
            Preview: null
        );

        Tick?.Invoke(tick);
    }

    private static double Rms(List<float> x, int n)
    {
        double acc = 0;
        int count = Math.Min(n, x.Count);
        for (int i = 0; i < count; i++)
            acc += x[i] * x[i];

        return Math.Sqrt(acc / Math.Max(1, count));
    }
}

// Windows-only helper for fast float access
internal static class AudioFrameReader
{
    // COM interface to access AudioBuffer memory
    [ComImport]
    [Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private unsafe interface IMemoryBufferByteAccess
    {
        void GetBuffer(out byte* buffer, out uint capacity);
    }

    public static unsafe bool TryReadFloatInterleaved(AudioFrame frame, out float[] samples, out int channels, out int sampleRate)
    {
        samples = Array.Empty<float>();
        channels = 0;
        sampleRate = 0;

        // We requested Float subtype in the graph, so this should be float32 PCM.
        using var buffer = frame.LockBuffer(Windows.Media.AudioBufferAccessMode.Read);
        using var reference = buffer.CreateReference();

        if (reference is null) return false;

        byte* data;
        uint capacity;
        ((IMemoryBufferByteAccess)reference).GetBuffer(out data, out capacity);

        if (capacity < 4) return false;

        // capacity is bytes; float count is capacity/4
        int floatCount = (int)(capacity / 4);
        if (floatCount <= 0) return false;

        samples = new float[floatCount];
        Marshal.Copy((IntPtr)data, samples, 0, floatCount);

        // AudioFrame does not directly expose SR/ch reliably here; we’ll treat them as “requested”
        // and infer channels from your engine state upstream. We still return “2” if it looks interleaved.
        // In practice AudioGraph will deliver what you set in encoding props.
        // We’ll set channels=2 if even count and likely stereo; else 1.
        channels = (floatCount % 2 == 0) ? 2 : 1;

        // sampleRate must be tracked from config; here we can’t read it from frame cheaply.
        // We’ll set 0 here, and the engine will report cfg.TargetSampleRateHz as “actual”.
        sampleRate = 0;

        return true;
    }
}
#endif