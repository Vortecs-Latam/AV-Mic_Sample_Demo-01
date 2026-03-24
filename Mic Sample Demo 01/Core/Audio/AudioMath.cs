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

    private static byte[] FloatToPcm16Bytes(float[] samples)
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
}