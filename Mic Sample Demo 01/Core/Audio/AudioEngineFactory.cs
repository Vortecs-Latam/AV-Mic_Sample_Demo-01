using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio;

public sealed class AudioEngineFactory
{
    private readonly IEnumerable<IAudioEngineProvider> _providers;
    private readonly ILogger<AudioEngineFactory> _log;

    public AudioEngineFactory(IEnumerable<IAudioEngineProvider> providers, ILogger<AudioEngineFactory> log)
    {
        _providers = providers;
        _log = log;
    }
    public async Task<IAudioEngine> CreateBestAsync(AudioEngineConfig cfg, CancellationToken ct = default)
    {
        _log.LogInformation(
            "Audio engine selection started. RequestedSampleRateHz={RequestedSampleRateHz}, RequestedChannels={RequestedChannels}, Mode={Mode}, Level={Level}, WindowSeconds={WindowSeconds}, Overlap={Overlap}, FftSize={FftSize}",
            cfg.TargetSampleRateHz,
            cfg.RequestedChannels,
            cfg.Mode,
            cfg.Level,
            cfg.WindowSeconds,
            cfg.Overlap,
            cfg.FftSize);


        // Probe all providers, choose best match.
        var scored = new List<(IAudioEngineProvider p, AudioEngineCapabilities cap, int score)>();

        foreach (var p in _providers)
        {
            _log.LogInformation("Probing audio engine provider: {Provider}", p.GetType().Name);

            var cap = await p.ProbeAsync(ct);

            _log.LogInformation(
                "Provider {Provider} capabilities: SupportsCapture={SupportsCapture}, SupportsTwoChannelCapture={SupportsTwoChannelCapture}, ChannelReality={ChannelReality}, SupportsDoa={SupportsDoa}, SupportsLocalPreview={SupportsLocalPreview}, IsFallback={IsFallback}, Priority={Priority}, SupportedSampleRatesHz={SupportedSampleRatesHz}",
                p.GetType().Name,
                cap.SupportsCapture,
                cap.SupportsTwoChannelCapture,
                cap.ChannelReality,
                cap.SupportsDoa,
                cap.SupportsLocalPreview,
                cap.IsFallback,
                cap.Priority,
                string.Join(",", cap.SupportedSampleRatesHz));

            // Skip providers that cannot capture at all
            if (!cap.SupportsCapture)
            {
                _log.LogWarning(
                    "Skipping provider {Provider} because SupportsCapture=false",
                    p.GetType().Name);

                continue;
            }

            int score = 0;

            score += cap.Priority;

            if (!cap.IsFallback)
                score += 100;

            if (cfg.Level != ProcessingLevel.FeaturesOnly && cap.SupportsDoa)
                score += 50;

            if (cfg.RequestedChannels >= 2 && cap.SupportsTwoChannelCapture)
                score += 20;

            if (cap.ChannelReality == ChannelReality.TrueStereo)
                score += 20;

            if (cap.ChannelReality == ChannelReality.StereoMixed)
                score -= 10;

            if (cap.SupportedSampleRatesHz.Contains(cfg.TargetSampleRateHz))
                score += 10;

            if (cfg.Mode == AudioRunMode.DemoWithLocalPreview && cap.SupportsLocalPreview)
                score += 5;


            // Prefer DOA capable if requested
            if (cfg.Level != ProcessingLevel.FeaturesOnly && cap.SupportsDoa) score += 50;

            // Prefer true stereo if requested
            if (cfg.RequestedChannels >= 2 && cap.SupportsTwoChannelCapture) score += 20;
            if (cap.ChannelReality == ChannelReality.TrueStereo) score += 20;
            if (cap.ChannelReality == ChannelReality.StereoMixed) score -= 10;

            // Prefer supports target sample rate
            if (cap.SupportedSampleRatesHz.Contains(cfg.TargetSampleRateHz)) score += 10;

            // Prefer preview if demo mode
            if (cfg.Mode == AudioRunMode.DemoWithLocalPreview && cap.SupportsLocalPreview) score += 5;

            scored.Add((p, cap, score));
            _log.LogInformation(
                "Provider {Provider} scored {Score}",
                p.GetType().Name,
                score);
        }

        if (scored.Count == 0)
            throw new InvalidOperationException("No audio engine providers available on this platform.");

        var best = scored.OrderByDescending(x => x.score).First();

        // If DOA requested but impossible, downgrade to features-only (graceful)
        var finalCfg = cfg;
        if (cfg.Level != ProcessingLevel.FeaturesOnly && !best.cap.SupportsDoa)
            finalCfg = cfg with { Level = ProcessingLevel.FeaturesOnly, RequestedChannels = 1 };

        _log.LogInformation(
            "Selected provider {Provider} with final config: RequestedSampleRateHz={RequestedSampleRateHz}, RequestedChannels={RequestedChannels}, Mode={Mode}, Level={Level}",
            best.p.GetType().Name,
            finalCfg.TargetSampleRateHz,
            finalCfg.RequestedChannels,
            finalCfg.Mode,
            finalCfg.Level);

        return await best.p.CreateAsync(finalCfg, ct);
    }
}