using System;
using System.Collections.Generic;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public static class WaveformGenerator
    {
        private const int SAMPLE_RATE = 16000;
        private const double DURATION_SEC = 10.0;
        private const int N_SAMPLES = (int)(SAMPLE_RATE * DURATION_SEC);

        public static List<double> GenerateWaveform()
        {
            var waveform = new List<double>(N_SAMPLES);

            for (int i = 0; i < N_SAMPLES; i++)
            {
                double t = (double)i / SAMPLE_RATE;

                if (t >= 2.0 && t < 4.0)
                {
                    waveform.Add(0.0);
                    continue;
                }

                double sample = 0.4 * Math.Sin(2 * Math.PI * 440 * t);
                sample += 0.2 * Math.Sin(2 * Math.PI * 880 * t);

                if (t >= 5.0 && t < 7.0)
                {
                    sample += 0.35 * Math.Sin(2 * Math.PI * 1200 * t);
                }

                sample = Math.Max(-1.0, Math.Min(1.0, sample));
                sample = Math.Round(sample, 6);

                waveform.Add(sample);
            }

            return waveform;
        }
    }
}
