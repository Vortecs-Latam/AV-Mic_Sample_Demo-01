using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioSampleCaptureService
    {
        Task<CapturedAudioSample> CaptureAsync(
            TimeSpan duration,
            CancellationToken ct = default);
    }

    
}
