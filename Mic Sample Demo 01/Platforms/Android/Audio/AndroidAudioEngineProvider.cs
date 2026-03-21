#if ANDROID
using System;
using System.Threading;
using System.Threading.Tasks;
using Android.Media;
using Mic_Sample_Demo_01.Core.Audio;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Platforms.Android.Audio;

public sealed class AndroidAudioEngineProvider : IAudioEngineProvider
{
    private readonly ILogger<AndroidAudioEngineProvider> _log;
    private readonly ILoggerFactory _loggerFactory;
    public string Name => "AndroidAudioEngine (LIVE MIC via AudioRecord)";

    public AndroidAudioEngineProvider(
    ILogger<AndroidAudioEngineProvider> log,
    ILoggerFactory loggerFactory)
    {
        _log = log;
        _loggerFactory = loggerFactory;
    }

    public async Task<AudioEngineCapabilities> ProbeAsync(CancellationToken ct = default)
    {
        // If permission isn't granted yet, we must say we can't capture,
        // otherwise the factory might select us and StartAsync will fail.
        var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted)
            return NotAvailable();

        // Probe mono (reliable baseline) + stereo (best-effort)
        bool monoOk = TryInit(16000, ChannelIn.Mono);
        bool stereoOk = TryInit(16000, ChannelIn.Stereo);

        if (!monoOk && !stereoOk)
            return NotAvailable();

        return new AudioEngineCapabilities(
            SupportsCapture: true,
            SupportsTwoChannelCapture: stereoOk,
            ChannelReality: ChannelReality.Unknown, // runtime decides real channel behavior
            SupportedSampleRatesHz: new[] { 16000, 48000 },
            SupportsDoa: false,
            SupportsLocalPreview: false,
            IsFallback: false,
            Priority: 100
);
    }

    public Task<IAudioEngine> CreateAsync(AudioEngineConfig cfg, CancellationToken ct = default)
        => Task.FromResult<IAudioEngine>(new AndroidAudioEngine(cfg));

    private static bool TryInit(int sampleRate, ChannelIn channelIn)
    {
        try
        {
            var fmt = Encoding.Pcm16bit;
            int minBytes = AudioRecord.GetMinBufferSize(sampleRate, channelIn, fmt);
            if (minBytes <= 0) return false;

            using var rec = new AudioRecord(
                AudioSource.Mic,
                sampleRate,
                channelIn,
                fmt,
                minBytes * 2
            );

            return rec.State == State.Initialized;
        }
        catch
        {
            return false;
        }
    }

    private static AudioEngineCapabilities NotAvailable() => new(
     SupportsCapture: false,
     SupportsTwoChannelCapture: false,
     ChannelReality: ChannelReality.Unknown,
     SupportedSampleRatesHz: Array.Empty<int>(),
     SupportsDoa: false,
     SupportsLocalPreview: false,
     IsFallback: false,
     Priority: 0
 );
}
#endif