

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

public interface IWavExportService
{
    Task<string> ExportAsync(ReplayAudioClip clip, string fileName, CancellationToken ct = default);
}
