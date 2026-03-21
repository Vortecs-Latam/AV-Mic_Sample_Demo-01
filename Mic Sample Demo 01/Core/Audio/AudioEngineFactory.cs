using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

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
        var scored = new List<(IAudioEngineProvider Provider, AudioEngineCapabilities Capabilities, int Score)>();

        foreach (var provider in _providers)
        {
            _log.LogInformation("Probing audio engine provider: {Provider}", provider.GetType().Name);

            AudioEngineCapabilities capabilities;

            try
            {
                capabilities = await provider.ProbeAsync(ct);
            }
            catch (Exception ex)
            {
                _log.LogWarning(
                    ex,
                    "Provider {Provider} probe threw an exception and will be treated as unavailable.",
                    provider.GetType().Name);
                continue;
            }

            _log.LogInformation(
                "Provider {Provider} capabilities: SupportsCapture={SupportsCapture}, SupportsTwoChannelCapture={SupportsTwoChannelCapture}, ChannelReality={ChannelReality}, SupportsDoa={SupportsDoa}, SupportsLocalPreview={SupportsLocalPreview}, IsFallback={IsFallback}, Priority={Priority}, SupportedSampleRatesHz={SupportedSampleRatesHz}",
                provider.GetType().Name,
                capabilities.SupportsCapture,
                capabilities.SupportsTwoChannelCapture,
                capabilities.ChannelReality,
                capabilities.SupportsDoa,
                capabilities.SupportsLocalPreview,
                capabilities.IsFallback,
                capabilities.Priority,
                string.Join(",", capabilities.SupportedSampleRatesHz));

            // Skip providers that cannot capture at all
            if (!capabilities.SupportsCapture)
            {
                _log.LogWarning(
                    "Skipping provider {Provider} because SupportsCapture=false",
                    provider.GetType().Name);
                continue;
            }

            int score = ScoreProvider(cfg, capabilities);

            _log.LogInformation(
                "Provider {Provider} scored {Score}",
                provider.GetType().Name,
                score);

            scored.Add((provider, capabilities, score));
            
        }

        if (scored.Count == 0)
            throw new InvalidOperationException("No audio engine providers available on this platform.");

        var best = scored.OrderByDescending(x => x.Score).First();

        // If DOA requested but impossible, downgrade to features-only (graceful)
        var finalCfg = cfg;

        if (cfg.Level != ProcessingLevel.FeaturesOnly && !best.Capabilities.SupportsDoa)
            finalCfg = cfg with { Level = ProcessingLevel.FeaturesOnly, RequestedChannels = 1 };
        
        _log.LogInformation(
                "Selected provider {Provider} with final config: RequestedSampleRateHz={RequestedSampleRateHz}, RequestedChannels={RequestedChannels}, Mode={Mode}, Level={Level}",
                best.Provider.GetType().Name,
                finalCfg.TargetSampleRateHz,
                finalCfg.RequestedChannels,
                finalCfg.Mode,
                finalCfg.Level);

        return await best.Provider.CreateAsync(finalCfg, ct);
    }

    private static int ScoreProvider(AudioEngineConfig cfg, AudioEngineCapabilities capabilities)
    {
        int score = 0;

        score += capabilities.Priority;

        if (!capabilities.IsFallback)
            score += 100;

        if (cfg.Level != ProcessingLevel.FeaturesOnly && capabilities.SupportsDoa)
            score += 50;

        if (cfg.RequestedChannels >= 2 && capabilities.SupportsTwoChannelCapture)
            score += 20;

        if (capabilities.ChannelReality == ChannelReality.TrueStereo)
            score += 20;

        if (capabilities.ChannelReality == ChannelReality.StereoMixed)
            score -= 10;

        if (capabilities.SupportedSampleRatesHz.Contains(cfg.TargetSampleRateHz))
            score += 10;

        if (cfg.Mode == AudioRunMode.DemoWithLocalPreview && capabilities.SupportsLocalPreview)
            score += 5;

        return score;
    }
}