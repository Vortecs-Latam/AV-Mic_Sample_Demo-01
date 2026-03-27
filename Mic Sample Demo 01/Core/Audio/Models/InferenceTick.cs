using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Models
{
    public sealed record InferenceTick(
    long TimestampMs,
    DoaEstimate? Doa,
    float[] Features,
    AudioDiagnostics Diagnostics,
    short[]? Pcm16
);
}

// Features = DSP-oriented payload for downstream processing.
// Diagnostics = runtime truth + UI/debug/telemetry-friendly values.
