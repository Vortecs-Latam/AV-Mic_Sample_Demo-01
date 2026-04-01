using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IAudioSamplePipelineService
    {
        Task<AudioPipelineRunResult> RunAsync(
            TimeSpan duration,
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);

        Task<AudioPipelineRunResult> RunAsync(
            CapturedAudioSample captured,
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);

        Task<AudioPipelineRunResult> RunDirectSubmitAsync(
            TimeSpan duration,
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);

        Task<AudioPipelineRunResult> RunDirectSubmitAsync(
            CapturedAudioSample captured,
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);

        Task<AudioPipelineRunResult> RunTestWaveformSubmitAsync(
            string deviceId,
            Action<string>? report = null,
            CancellationToken ct = default);

        Task<FilteredAudioSample> FilterRecordedSampleAsync(
            CapturedAudioSample captured,
            Action<string>? report = null,
            CancellationToken ct = default);
    }
}