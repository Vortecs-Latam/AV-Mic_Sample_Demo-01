using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio;

public enum  AudioRunMode
{
    ProductionPrivacy,
    DemoWithLocalPreview
}

public enum  ProcessingLevel
{
    FeaturesOnly,
    GccPhatDoa,
    GccPhatPlusMlp
}

public enum  ChannelReality
{
    Unknown,
    MonoOnly,
    StereoMixed, // Identical L/R channels, or downmixed.
    TrueStereo
}

public sealed record AudioEngineConfig(
    int TargetSampleRateHz = 16000,
    double WindowSeconds = 1.0,
    double Overlap = 0.5,
    int FftSize = 512,
    int RequestedChannels = 2,
    AudioRunMode Mode = AudioRunMode.ProductionPrivacy,
    ProcessingLevel Level = ProcessingLevel.GccPhatDoa
    );

public sealed record AudioEngineCapabilities(
    bool SupportsCapture,
    bool SupportsTwoChannelCapture,
    ChannelReality ChannelReality,
    int[] SupportedSampleRatesHz,
    bool SupportsDoa,
    bool SupportsLocalPreview,
    bool IsFallback,
    int Priority
);

public sealed record DoaEstimate(
    double AzimuthDeg,
    double Uncertainty
);

public sealed record AudioDiagnostics(
    string ProviderName,
    int RequestedSampleRateHz,
    int RequestedChannels,
    int ActualSampleRateHz,
    int ActualChannels,
    int WindowSamples,
    int HopSamples,
    int PlatformBufferFrames,
    ChannelReality ChannelReality,
    double ProcessingMs,
    double RmsLinear,
    double PeakLinear,
    double RmsDbfs,
    double PeakDbfs,
    bool IsFallbackMode
);

// Features = DSP-oriented payload for downstream processing.
// Diagnostics = runtime truth + UI/debug/telemetry-friendly values.
public sealed record InferenceTick(
    long TimestampMs,
    DoaEstimate? Doa,
    float[] Features,
    AudioDiagnostics Diagnostics
);

public sealed record PreviewClip(
    string FilePath,
    int SampleRateHz,
    int Channels,
    double DurationSeconds
);
