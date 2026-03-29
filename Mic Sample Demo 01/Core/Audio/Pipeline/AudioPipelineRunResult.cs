namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class AudioPipelineRunResult
    {
        // Final processed sample ready for backend upload
        public FilteredAudioSample? Sample { get; init; }

        // Indicates if pipeline produced a valid output
        public bool HasOutput => Sample is not null;

        // Optional diagnostics (can be null)
        public string? Reason { get; init; }

        // Raw backend response body
        public string? ResponsePayload { get; init; }
    }
}
