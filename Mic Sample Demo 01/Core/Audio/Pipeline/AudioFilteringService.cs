using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class AudioFilteringService : IAudioFilteringService
    {
        private const int TargetSampleRate = 16000;
        private const int TargetChannelCount = 1;
        private const int TargetBitsPerSample = 16;
        private const int FrameDurationMs = 20;

        // 0.0f = hard mute speech frames
        // try 0.10f or 0.15f later if you want "attenuate instead of erase"
        private const float SpeechMaskGain = 0.0f;

        // small safety margin around speech frames
        private const int HangoverFramesBefore = 1;
        private const int HangoverFramesAfter = 1;

        private readonly ISpeechDetectionService _speechDetection;
        private readonly ILogger<AudioFilteringService> _log;

        public AudioFilteringService(
            ISpeechDetectionService speechDetection,
            ILogger<AudioFilteringService> log)
        {
            _speechDetection = speechDetection;
            _log = log;
        }

        public async Task<FilteredAudioSample> FilterAsync(
            CapturedAudioSample input,
            CancellationToken ct = default)
        {
            if (input is null)
                throw new ArgumentNullException(nameof(input));

            if (input.InterleavedPcm is null || input.InterleavedPcm.Length == 0)
                throw new ArgumentException("Captured sample contains no PCM data.", nameof(input));

            if (input.SampleRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(input), "Captured sample rate must be > 0.");

            if (input.ChannelCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(input), "Captured channel count must be > 0.");

            ct.ThrowIfCancellationRequested();

            _log.LogInformation(
                "Filtering started. SampleId={SampleId}, Rate={SampleRate}, Channels={Channels}, Bits={Bits}, DurationMs={DurationMs}, Samples={SampleCount}, Provider={Provider}",
                input.SampleId,
                input.SampleRate,
                input.ChannelCount,
                input.BitsPerSample,
                input.Duration.TotalMilliseconds,
                input.InterleavedPcm.Length,
                input.SourceProvider);

            // 1) Interleaved float PCM -> mono float
            float[] mono = input.ChannelCount == 1
                ? CopyArray(input.InterleavedPcm)
                : DownmixInterleavedToMono(input.InterleavedPcm, input.ChannelCount);

            ct.ThrowIfCancellationRequested();

            // 2) Resample to 16 kHz mono float
            float[] mono16k = input.SampleRate == TargetSampleRate
                ? mono
                : ResampleLinear(mono, input.SampleRate, TargetSampleRate);

            ct.ThrowIfCancellationRequested();

            // 3) Convert to PCM16 bytes for VAD
            byte[] pcm16 = FloatToPcm16Bytes(mono16k);

            // 4) Detect speech by frames
            SpeechDetectionResult detection = await _speechDetection.DetectSpeechAsync(
                pcm16,
                TargetSampleRate,
                FrameDurationMs,
                ct);

            ct.ThrowIfCancellationRequested();

            // 5) Expand speech frames slightly to avoid edge clipping
            bool[] expandedSpeechFrames = ExpandSpeechFrames(
                detection.SpeechFrames,
                HangoverFramesBefore,
                HangoverFramesAfter);

            // 6) Apply mask on mono16k float waveform
            float[] masked = ApplyFrameMask(
                mono16k,
                expandedSpeechFrames,
                TargetSampleRate,
                FrameDurationMs,
                SpeechMaskGain);

            // 7) Build output
            var output = new FilteredAudioSample(
                SampleId: input.SampleId,
                TimestampUtc: input.TimestampUtc,
                SampleRate: TargetSampleRate,
                ChannelCount: TargetChannelCount,
                Duration: TimeSpan.FromSeconds((double)masked.Length / TargetSampleRate),
                MaskedWaveform: masked,
                ProcessingMode: SpeechMaskGain <= 0.0001f ? "speech_zero_mask_vad" : "speech_attenuation_vad",
                SourceProvider: input.SourceProvider,
                DoaDeg: null
            );

            _log.LogInformation(
                "Filtering completed. SampleId={SampleId}, InputRate={InputRate}, OutputRate={OutputRate}, InputChannels={InputChannels}, OutputChannels={OutputChannels}, Frames={Frames}, SpeechFrames={SpeechFrames}, MaskedSamples={MaskedSamples}",
                input.SampleId,
                input.SampleRate,
                output.SampleRate,
                input.ChannelCount,
                output.ChannelCount,
                detection.TotalFrames,
                CountTrue(expandedSpeechFrames),
                output.MaskedWaveform.Length);

            return output;
        }

        private static float[] CopyArray(float[] input)
        {
            var copy = new float[input.Length];
            Array.Copy(input, copy, input.Length);
            return copy;
        }

        private static float[] DownmixInterleavedToMono(float[] interleaved, int channelCount)
        {
            if (channelCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(channelCount));

            int frameCount = interleaved.Length / channelCount;
            var mono = new float[frameCount];

            int src = 0;
            for (int i = 0; i < frameCount; i++)
            {
                float sum = 0f;
                for (int ch = 0; ch < channelCount; ch++)
                    sum += interleaved[src++];

                mono[i] = ClampToUnit(sum / channelCount);
            }

            return mono;
        }

        private static float[] ResampleLinear(float[] input, int sourceRate, int targetRate)
        {
            if (input.Length == 0)
                return Array.Empty<float>();

            if (sourceRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(sourceRate));

            if (targetRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(targetRate));

            if (sourceRate == targetRate)
                return CopyArray(input);

            double ratio = (double)targetRate / sourceRate;
            int outputLength = Math.Max(1, (int)Math.Round(input.Length * ratio));
            var output = new float[outputLength];

            for (int i = 0; i < outputLength; i++)
            {
                double sourceIndex = i / ratio;
                int i0 = (int)Math.Floor(sourceIndex);
                int i1 = Math.Min(i0 + 1, input.Length - 1);
                double frac = sourceIndex - i0;

                float s0 = input[i0];
                float s1 = input[i1];

                output[i] = ClampToUnit((float)(s0 + ((s1 - s0) * frac)));
            }

            return output;
        }

        private static byte[] FloatToPcm16Bytes(float[] samples)
        {
            var bytes = new byte[samples.Length * 2];

            int bi = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = FloatToPcm16(samples[i]);
                bytes[bi++] = (byte)(pcm & 0xFF);
                bytes[bi++] = (byte)((pcm >> 8) & 0xFF);
            }

            return bytes;
        }

        private static short FloatToPcm16(float value)
        {
            float clamped = ClampToUnit(value);

            // special-case 1.0f so it does not overflow to -32768
            if (clamped >= 1.0f)
                return short.MaxValue;

            if (clamped <= -1.0f)
                return short.MinValue;

            return (short)Math.Round(clamped * 32768.0f);
        }

        private static bool[] ExpandSpeechFrames(bool[] speechFrames, int before, int after)
        {
            if (speechFrames.Length == 0)
                return Array.Empty<bool>();

            var expanded = new bool[speechFrames.Length];

            for (int i = 0; i < speechFrames.Length; i++)
            {
                if (!speechFrames[i])
                    continue;

                int start = Math.Max(0, i - before);
                int end = Math.Min(speechFrames.Length - 1, i + after);

                for (int j = start; j <= end; j++)
                    expanded[j] = true;
            }

            return expanded;
        }

        private static float[] ApplyFrameMask(
            float[] mono16k,
            bool[] speechFrames,
            int sampleRate,
            int frameDurationMs,
            float speechGain)
        {
            var output = CopyArray(mono16k);

            int samplesPerFrame = sampleRate * frameDurationMs / 1000;
            int frameCount = Math.Min(speechFrames.Length, output.Length / samplesPerFrame);

            for (int frame = 0; frame < frameCount; frame++)
            {
                if (!speechFrames[frame])
                    continue;

                int start = frame * samplesPerFrame;
                int end = Math.Min(start + samplesPerFrame, output.Length);

                for (int i = start; i < end; i++)
                    output[i] *= speechGain;
            }

            return output;
        }

        private static int CountTrue(bool[] values)
        {
            int count = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i])
                    count++;
            }

            return count;
        }

        private static float ClampToUnit(float value)
        {
            if (value > 1f) return 1f;
            if (value < -1f) return -1f;
            return value;
        }
    }
}