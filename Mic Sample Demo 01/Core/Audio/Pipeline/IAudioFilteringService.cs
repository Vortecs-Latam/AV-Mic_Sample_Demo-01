using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioFilteringService
    {
        Task<FilteredAudioSample> CreateMaskedWaveformAsync(
            CapturedAudioSample input,
            CancellationToken ct = default);
    }
}
