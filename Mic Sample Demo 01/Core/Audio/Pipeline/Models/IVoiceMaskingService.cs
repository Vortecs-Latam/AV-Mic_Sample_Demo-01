namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public interface IVoiceMaskingService
{
    byte[] ApplySpeechMask(
        byte[] pcm16Mono16Khz,
        bool[] speechFrames,
        int sampleRate,
        int frameDurationMs);
}