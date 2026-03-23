#if ANDROID
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Platforms.Android.NativeBridge;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;


namespace Mic_Sample_Demo_01.Platforms.Android.Audio
{
    public sealed class AndroidWebRtcSpeechDetectionService : ISpeechDetectionService
    {
        private readonly ILogger<AndroidWebRtcSpeechDetectionService> _log;

        public AndroidWebRtcSpeechDetectionService(
            ILogger<AndroidWebRtcSpeechDetectionService> log)
        {
            _log = log;
        }

        public Task<SpeechDetectionResult> DetectSpeechAsync(
            byte[] pcm16Mono16Khz,
            int sampleRate,
            int frameDurationMs = 20,
            CancellationToken ct = default)
        {
            if (pcm16Mono16Khz is null)
                throw new ArgumentNullException(nameof(pcm16Mono16Khz));

            if (sampleRate != 16000)
                throw new ArgumentOutOfRangeException(nameof(sampleRate), "WebRTC VAD path currently expects 16000 Hz.");

            if (frameDurationMs is not (10 or 20 or 30))
                throw new ArgumentOutOfRangeException(nameof(frameDurationMs), "Frame duration must be 10, 20, or 30 ms.");

            if ((pcm16Mono16Khz.Length % 2) != 0)
                throw new ArgumentException("PCM16 buffer length must be even.", nameof(pcm16Mono16Khz));

            int bytesPerSample = 2;
            int samplesPerFrame = sampleRate * frameDurationMs / 1000;
            int bytesPerFrame = samplesPerFrame * bytesPerSample;

            if (WebRtcVadNative.ValidRateAndFrameLength(sampleRate, samplesPerFrame) != 1)
                throw new InvalidOperationException($"Invalid VAD format: rate={sampleRate}, frameSamples={samplesPerFrame}");

            int totalFrames = pcm16Mono16Khz.Length / bytesPerFrame;
            var speechFrames = new bool[totalFrames];
            int speechCount = 0;

            IntPtr vad = IntPtr.Zero;
            GCHandle pinned = default;

            try
            {
                vad = WebRtcVadNative.Create(mode: 2); // start conservative
                if (vad == IntPtr.Zero)
                    throw new InvalidOperationException("Failed to create native WebRTC VAD instance.");

                pinned = GCHandle.Alloc(pcm16Mono16Khz, GCHandleType.Pinned);
                IntPtr basePtr = pinned.AddrOfPinnedObject();

                for (int i = 0; i < totalFrames; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    IntPtr framePtr = IntPtr.Add(basePtr, i * bytesPerFrame);

                    int result = WebRtcVadNative.ProcessFrame(
                        vad,
                        sampleRate,
                        framePtr,
                        samplesPerFrame);

                    if (result < 0)
                        throw new InvalidOperationException($"Native VAD failed at frame {i}.");

                    bool isSpeech = result == 1;
                    speechFrames[i] = isSpeech;

                    if (isSpeech)
                        speechCount++;
                }

                _log.LogInformation(
                    "Android WebRTC VAD processed {FrameCount} frames, speech={SpeechCount}, rate={SampleRate}, frameMs={FrameMs}",
                    totalFrames,
                    speechCount,
                    sampleRate,
                    frameDurationMs);

                var output = new SpeechDetectionResult
                {
                    SpeechFrames = speechFrames,
                    SampleRate = sampleRate,
                    FrameDurationMs = frameDurationMs,
                    TotalFrames = totalFrames,
                    SpeechFrameCount = speechCount,
                    Detector = "Android.WebRtcVad"
                };

                return Task.FromResult(output);
            }
            finally
            {
                if (pinned.IsAllocated)
                    pinned.Free();

                if (vad != IntPtr.Zero)
                    WebRtcVadNative.Destroy(vad);
            }
        }
    }
}
#endif