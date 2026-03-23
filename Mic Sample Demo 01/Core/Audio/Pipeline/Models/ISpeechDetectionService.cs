using System.Threading;
using System.Threading.Tasks;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface ISpeechDetectionService
    {
        Task<SpeechDetectionResult> DetectSpeechAsync(
            byte[] pcm16Mono16Khz,
            int sampleRate,
            int frameDurationMs = 20,
            CancellationToken ct = default);
    }
}
