using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public sealed class WavExportService : IWavExportService
{
    private readonly ILogger<WavExportService> _log;

    public WavExportService(ILogger<WavExportService> log)
    {
        _log = log;
    }

    public async Task<string> ExportAsync(
        ReplayAudioClip clip,
        string fileName,
        CancellationToken ct = default)
    {
        if (clip is null)
            throw new ArgumentNullException(nameof(clip));

        if (clip.Pcm16Bytes is null || clip.Pcm16Bytes.Length == 0)
            throw new ArgumentException("Replay clip contains no PCM16 data.", nameof(clip));

        if (clip.SampleRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(clip), "SampleRate must be > 0.");

        if (clip.Channels <= 0)
            throw new ArgumentOutOfRangeException(nameof(clip), "Channels must be > 0.");

        if ((clip.Pcm16Bytes.Length % 2) != 0)
            throw new ArgumentException("PCM16 byte length must be even.", nameof(clip));

        ct.ThrowIfCancellationRequested();

        var safeFileName = SanitizeFileName(fileName);
        if (!safeFileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            safeFileName += ".wav";

        string outputPath = Path.Combine(FileSystem.CacheDirectory, safeFileName);

        const short bitsPerSample = 16;
        short channels = checked((short)clip.Channels);
        int sampleRate = clip.SampleRate;
        int byteRate = sampleRate * channels * (bitsPerSample / 8);
        short blockAlign = checked((short)(channels * (bitsPerSample / 8)));
        int dataSize = clip.Pcm16Bytes.Length;
        int riffChunkSize = 36 + dataSize;

        _log.LogInformation(
            "Exporting WAV. Path={Path}, Kind={Kind}, SampleRate={SampleRate}, Channels={Channels}, DataBytes={DataBytes}, DurationMs={DurationMs}",
            outputPath,
            clip.Kind,
            clip.SampleRate,
            clip.Channels,
            clip.Pcm16Bytes.Length,
            clip.Duration.TotalMilliseconds);

        await using var fs = new FileStream(
            outputPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await using var writer = new BinaryWriter(fs);

        // RIFF header
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(riffChunkSize);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

        // fmt chunk
        writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);                 // PCM fmt chunk size
        writer.Write((short)1);           // AudioFormat = 1 => PCM
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write(blockAlign);
        writer.Write(bitsPerSample);

        // data chunk
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);
        writer.Write(clip.Pcm16Bytes);

        await fs.FlushAsync(ct);

        _log.LogInformation("WAV export completed. Path={Path}", outputPath);

        return outputPath;
    }

    private static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = $"replay_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}.wav";

        foreach (char c in Path.GetInvalidFileNameChars())
            fileName = fileName.Replace(c, '_');

        return fileName;
    }
}