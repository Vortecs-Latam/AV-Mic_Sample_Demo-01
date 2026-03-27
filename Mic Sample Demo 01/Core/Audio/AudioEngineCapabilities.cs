using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio
{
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
}
