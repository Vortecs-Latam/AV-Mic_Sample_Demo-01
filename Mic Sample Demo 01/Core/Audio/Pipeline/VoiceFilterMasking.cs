using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    internal static class VoiceFilterMasking
    {
        public const int DefaultFrameDurationMs = 20;
        public const int DefaultSampleRate = 16000;
        public const float DefaultSpeechMaskGain = 0.0f;
        public const int DefaultHangoverFramesBefore = 1;
        public const int DefaultHangoverFramesAfter = 1;

        public static VoiceFilterResult ApplySpeechFrames(
            float[] mono16k,
            SpeechDetectionResult detection,
            string processingMode,
            string providerName,
            float speechGain = DefaultSpeechMaskGain,
            int before = DefaultHangoverFramesBefore,
            int after = DefaultHangoverFramesAfter)
        {
            bool[] expandedSpeechFrames = ExpandSpeechFrames(detection.SpeechFrames, before, after);
            float[] masked = ApplyFrameMask(mono16k, expandedSpeechFrames, detection.SampleRate, detection.FrameDurationMs, speechGain);

            return new VoiceFilterResult(
                MaskedWaveform: masked,
                ProcessingMode: processingMode,
                FilterProvider: providerName,
                SpeechFrames: CountTrue(expandedSpeechFrames),
                TotalFrames: detection.TotalFrames);
        }

        public static SpeechDetectionResult DetectByEnergyAndZeroCrossing(
            float[] mono16k,
            int sampleRate = DefaultSampleRate,
            int frameDurationMs = DefaultFrameDurationMs,
            float energyMultiplier = 2.2f,
            double minZeroCrossRate = 0.02,
            double maxZeroCrossRate = 0.35,
            string detectorName = "Software.EnergyZcr")
        {
            int samplesPerFrame = sampleRate * frameDurationMs / 1000;
            if (samplesPerFrame <= 0)
                throw new InvalidOperationException("Invalid frame configuration.");

            int totalFrames = mono16k.Length / samplesPerFrame;
            if (totalFrames <= 0)
            {
                return new SpeechDetectionResult
                {
                    SpeechFrames = Array.Empty<bool>(),
                    SampleRate = sampleRate,
                    FrameDurationMs = frameDurationMs,
                    TotalFrames = 0,
                    SpeechFrameCount = 0,
                    Detector = detectorName
                };
            }

            var frameRms = new float[totalFrames];
            var frameZcr = new double[totalFrames];
            float rmsSum = 0f;

            for (int frame = 0; frame < totalFrames; frame++)
            {
                int start = frame * samplesPerFrame;
                int end = start + samplesPerFrame;
                double sumSq = 0;
                int zeroCrossings = 0;
                float prev = mono16k[start];

                for (int i = start; i < end; i++)
                {
                    float v = mono16k[i];
                    sumSq += v * v;
                    if (i > start)
                    {
                        if ((prev >= 0f && v < 0f) || (prev < 0f && v >= 0f))
                            zeroCrossings++;
                    }
                    prev = v;
                }

                float rms = (float)Math.Sqrt(sumSq / samplesPerFrame);
                frameRms[frame] = rms;
                frameZcr[frame] = (double)zeroCrossings / samplesPerFrame;
                rmsSum += rms;
            }

            float avgRms = rmsSum / totalFrames;
            float threshold = Math.Clamp(avgRms * energyMultiplier, 0.008f, 0.20f);
            var speechFrames = new bool[totalFrames];
            int speechCount = 0;

            for (int frame = 0; frame < totalFrames; frame++)
            {
                bool isSpeechLike = frameRms[frame] >= threshold &&
                                    frameZcr[frame] >= minZeroCrossRate &&
                                    frameZcr[frame] <= maxZeroCrossRate;

                speechFrames[frame] = isSpeechLike;
                if (isSpeechLike)
                    speechCount++;
            }

            return new SpeechDetectionResult
            {
                SpeechFrames = speechFrames,
                SampleRate = sampleRate,
                FrameDurationMs = frameDurationMs,
                TotalFrames = totalFrames,
                SpeechFrameCount = speechCount,
                Detector = detectorName
            };
        }

        public static SpeechDetectionResult DetectByAdaptiveEnergy(
            float[] mono16k,
            int sampleRate = DefaultSampleRate,
            int frameDurationMs = DefaultFrameDurationMs,
            float baselinePercentile = 0.2f,
            float noiseFloorMultiplier = 3.0f,
            string detectorName = "Software.AdaptiveEnergy")
        {
            int samplesPerFrame = sampleRate * frameDurationMs / 1000;
            int totalFrames = mono16k.Length / samplesPerFrame;
            if (totalFrames <= 0)
            {
                return new SpeechDetectionResult
                {
                    SpeechFrames = Array.Empty<bool>(),
                    SampleRate = sampleRate,
                    FrameDurationMs = frameDurationMs,
                    TotalFrames = 0,
                    SpeechFrameCount = 0,
                    Detector = detectorName
                };
            }

            var rms = new float[totalFrames];
            for (int frame = 0; frame < totalFrames; frame++)
            {
                int start = frame * samplesPerFrame;
                int end = start + samplesPerFrame;
                double sumSq = 0;
                for (int i = start; i < end; i++)
                {
                    float v = mono16k[i];
                    sumSq += v * v;
                }
                rms[frame] = (float)Math.Sqrt(sumSq / samplesPerFrame);
            }

            float[] sorted = (float[])rms.Clone();
            Array.Sort(sorted);
            int percentileIndex = Math.Clamp((int)(sorted.Length * baselinePercentile), 0, sorted.Length - 1);
            float noiseFloor = sorted[percentileIndex];
            float threshold = Math.Clamp(noiseFloor * noiseFloorMultiplier, 0.010f, 0.20f);

            var speechFrames = new bool[totalFrames];
            int speechCount = 0;
            for (int frame = 0; frame < totalFrames; frame++)
            {
                bool isSpeechLike = rms[frame] >= threshold;
                speechFrames[frame] = isSpeechLike;
                if (isSpeechLike)
                    speechCount++;
            }

            return new SpeechDetectionResult
            {
                SpeechFrames = speechFrames,
                SampleRate = sampleRate,
                FrameDurationMs = frameDurationMs,
                TotalFrames = totalFrames,
                SpeechFrameCount = speechCount,
                Detector = detectorName
            };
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

        private static float[] ApplyFrameMask(float[] mono16k, bool[] speechFrames, int sampleRate, int frameDurationMs, float speechGain)
        {
            var output = AudioMath.CopyArray(mono16k);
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
    }
}
