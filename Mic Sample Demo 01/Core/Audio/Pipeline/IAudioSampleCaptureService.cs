using System;
using System.Collections.Generic;
using System.Text;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;


namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioSampleCaptureService
    {
        Task<CapturedAudioSample> CaptureAsync(
            TimeSpan duration,
            CancellationToken ct = default);
    }

    
}
