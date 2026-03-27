namespace Mic_Sample_Demo_01.Core.Audio;

public static class AudioMath
{
    private const double MinLinear = 1e-8;
    private const double MinDbfs = -160.0;

    public static double Rms(List<float> x, int n)
    {
        double acc = 0;
        int count = Math.Min(n, x.Count);
        for (int i = 0; i < count; i++)
            acc += x[i] * x[i];

        return Math.Sqrt(acc / Math.Max(1, count));
    }

    public static double Peak(List<float> x, int n)
    {
        double p = 0;
        int count = Math.Min(n, x.Count);
        for (int i = 0; i < count; i++)
        {
            var a = Math.Abs(x[i]);
            if (a > p) p = a;
        }
        return p;
    }

    public static double RmsDiff(List<float> a, List<float> b, int n)
    {
        double acc = 0;
        int count = Math.Min(n, Math.Min(a.Count, b.Count));
        for (int i = 0; i < count; i++)
        {
            double d = a[i] - b[i];
            acc += d * d;
        }

        return Math.Sqrt(acc / Math.Max(1, count));
    }

    public static double LinearToDbfs(double value)
    {
        double clamped = Math.Max(Math.Abs(value), MinLinear);
        double db = 20.0 * Math.Log10(clamped);
        return Math.Max(db, MinDbfs);
    }

    public static byte[] FloatToPcm16Bytes(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short pcm = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
            bytes[i * 2] = (byte)(pcm & 0xFF);
            bytes[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
        }
        return bytes;
    }

    public static float[] CopyArray(float[] input)
    {
        var copy = new float[input.Length];
        Array.Copy(input, copy, input.Length);
        return copy;
    }

    public static float[] DownmixInterleavedToMono(float[] interleaved, int channelCount)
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

    public static float[] ResampleLinear(float[] input, int sourceRate, int targetRate)
    {
        if (input.Length == 0)
            return Array.Empty<float>();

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

    public static float ClampToUnit(float value)
    {
        if (value > 1f) return 1f;
        if (value < -1f) return -1f;
        return value;
    }
}