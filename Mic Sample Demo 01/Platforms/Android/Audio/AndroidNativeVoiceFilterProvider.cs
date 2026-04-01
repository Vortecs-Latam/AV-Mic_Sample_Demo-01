#if ANDROID
using Mic_Sample_Demo_01.Core.Audio;    
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Android.Audio
{
    public sealed class AndroidNativeVoiceFilterProvider : IVoiceFilterProvider
    {
        private readonly ISpeechDetectionService _speechDetection;
        private readonly ILogger<AndroidNativeVoiceFilterProvider> _log;

        public AndroidNativeVoiceFilterProvider(
            ISpeechDetectionService speechDetection,
            ILogger<AndroidNativeVoiceFilterProvider> log)
        {
            _speechDetection = speechDetection;
            _log = log;
        }

        public VoiceFilterProviderKind Kind => VoiceFilterProviderKind.NativeAndroid;
        public string Name => "NativeAndroid.WebRtcVad";
        public bool IsAvailable => true;

        public async Task<VoiceFilterResult> ApplyAsync(VoiceFilterRequest request, CancellationToken ct = default)
        {
            byte[] pcm16 = AudioMath.FloatToPcm16Bytes(request.Mono16KhzWaveform);
            var detection = await _speechDetection.DetectSpeechAsync(
                pcm16,
                request.SampleRate,
                VoiceFilterMasking.DefaultFrameDurationMs,
                ct);

            var result = VoiceFilterMasking.ApplySpeechFrames(
                request.Mono16KhzWaveform,
                detection,
                processingMode: "speech_zero_mask_native_android",
                providerName: Name);

            _log.LogInformation(
                "Android native voice filter applied. Frames={Frames}, SpeechFrames={SpeechFrames}",
                result.TotalFrames,
                result.SpeechFrames);

            return result;
        }
    }
}
#endif
