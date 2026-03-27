using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline;

public static class AudioResampleHelpers
{
    public static float[] ToMono16Khz(float[] pcm, int inputSampleRate, int inputChannels)
    {
        var mono = inputChannels == 1
            ? pcm
            : DownmixToMono(pcm, inputChannels);

        return inputSampleRate == 16000
            ? ClampUnit(mono)
            : ResampleLinear(mono, inputSampleRate, 16000);
    }

    private static float[] DownmixToMono(float[] interleaved, int channels)
    {
        var frameCount = interleaved.Length / channels;
        var mono = new float[frameCount];

        for (int i = 0; i < frameCount; i++)
        {
            float sum = 0f;
            for (int c = 0; c < channels; c++)
                sum += interleaved[i * channels + c];

            mono[i] = sum / channels;
        }

        return ClampUnit(mono);
    }

    private static float[] ResampleLinear(float[] input, int srcRate, int dstRate)
    {
        if (input.Length == 0) return input;

        double ratio = (double)dstRate / srcRate;
        int outputLength = (int)Math.Round(input.Length * ratio);
        var output = new float[outputLength];

        for (int i = 0; i < outputLength; i++)
        {
            double srcPos = i / ratio;
            int i0 = (int)Math.Floor(srcPos);
            int i1 = Math.Min(i0 + 1, input.Length - 1);
            double frac = srcPos - i0;
            output[i] = (float)((1.0 - frac) * input[i0] + frac * input[i1]);
        }

        return ClampUnit(output);
    }

    private static float[] ClampUnit(float[] data)
    {
        var output = new float[data.Length];
        for (int i = 0; i < data.Length; i++)
            output[i] = Math.Clamp(data[i], -1f, 1f);
        return output;
    }
}
