using System;
using System.Collections.Generic;
using System.Text;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioFilteringService
    {
        Task<FilteredAudioSample> CreateMaskedWaveformAsync(
            CapturedAudioSample input,
            CancellationToken ct = default);
    }
}
