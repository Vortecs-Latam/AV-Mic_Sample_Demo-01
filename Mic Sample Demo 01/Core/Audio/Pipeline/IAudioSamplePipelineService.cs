using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioSamplePipelineService
    {
        Task<AudioPipelineRunResult> RunAsync(
            TimeSpan duration,
            string deviceId,
            CancellationToken ct = default);

        Task<AudioPipelineRunResult> RunDirectSubmitAsync(
            TimeSpan duration,
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);

        Task<AudioPipelineRunResult> RunTestWaveformSubmitAsync(
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);
    }
}
