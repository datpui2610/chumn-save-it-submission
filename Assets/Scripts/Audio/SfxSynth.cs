using System;
using System.IO;
using System.Text;

public static class SfxSynth
{
    public const int SampleRate = 44100;

    private const float TwoPi = 2f * (float)Math.PI;
    private const float PeakLevel = 0.8f;
    private const int NoiseSeed = 2610;
    private const float DroneShotLevel = 0.5f;

    public static float[] CreateExplosion()
    {
        const float duration = 0.32f;
        var samples = new float[(int)(SampleRate * duration)];
        var random = new Random(NoiseSeed);
        float filtered = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)SampleRate;
            float progress = t / duration;

            float cutoff = Lerp(0.5f, 0.04f, progress);
            filtered += cutoff * ((float)random.NextDouble() * 2f - 1f - filtered);

            float thump = (float)Math.Sin(TwoPi * Lerp(120f, 45f, progress) * t);
            float envelope = (float)Math.Exp(-9f * progress) * (1f - progress);

            samples[i] = (filtered * 1.6f + thump * 0.8f) * envelope;
        }

        return Normalize(samples);
    }

    public static float[] CreatePurchase()
    {
        const float duration = 0.28f;
        const float secondNoteAt = 0.09f;
        var samples = new float[(int)(SampleRate * duration)];

        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)SampleRate;
            samples[i] = Bell(t, 880f, duration) * 0.7f;

            if (t >= secondNoteAt)
                samples[i] += Bell(t - secondNoteAt, 1318.5f, duration - secondNoteAt);

            samples[i] *= 1f - t / duration;
        }

        return Normalize(samples);
    }

    public static float[] CreatePickup()
    {
        const float duration = 0.18f;
        const float secondNoteAt = 0.06f;
        var samples = new float[(int)(SampleRate * duration)];

        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)SampleRate;
            samples[i] = Bell(t, 1318.5f, duration) * 0.6f;

            if (t >= secondNoteAt)
                samples[i] += Bell(t - secondNoteAt, 1975.5f, duration - secondNoteAt);

            samples[i] *= 1f - t / duration;
        }

        return Normalize(samples);
    }

    public static float[] CreateShield()
    {
        const float duration = 0.5f;
        var samples = new float[(int)(SampleRate * duration)];
        float phase = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float progress = i / (float)samples.Length;
            float t = i / (float)SampleRate;

            phase += TwoPi * Lerp(220f, 880f, progress * progress) / SampleRate;

            float tremolo = 0.75f + 0.25f * (float)Math.Sin(TwoPi * 18f * t);
            float attack = Math.Min(1f, progress * 12f);
            float release = (1f - progress) * (1f - progress);

            samples[i] = ((float)Math.Sin(phase) + 0.35f * (float)Math.Sin(phase * 2f)) * tremolo * attack * release;
        }

        return Normalize(samples);
    }

    public static float[] CreateBomb()
    {
        const float duration = 1.1f;
        var samples = new float[(int)(SampleRate * duration)];
        var random = new Random(NoiseSeed);
        float filtered = 0f;
        float phase = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float progress = i / (float)samples.Length;

            float cutoff = Lerp(0.35f, 0.015f, progress);
            filtered += cutoff * ((float)random.NextDouble() * 2f - 1f - filtered);

            phase += TwoPi * Lerp(90f, 28f, progress) / SampleRate;

            float envelope = (float)Math.Exp(-4.5f * progress) * (1f - progress);

            samples[i] = (filtered * 1.4f + (float)Math.Sin(phase)) * envelope;
        }

        return Normalize(samples);
    }

    public static float[] CreateSlowTime()
    {
        const float duration = 0.7f;
        var samples = new float[(int)(SampleRate * duration)];
        float phase = 0f;
        float tremoloPhase = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float progress = i / (float)samples.Length;

            phase += TwoPi * Lerp(880f, 140f, (float)Math.Sqrt(progress)) / SampleRate;
            tremoloPhase += TwoPi * Lerp(22f, 4f, progress) / SampleRate;

            float tremolo = 0.7f + 0.3f * (float)Math.Sin(tremoloPhase);
            float attack = Math.Min(1f, progress * 20f);
            float release = (1f - progress) * (1f - progress);

            samples[i] = ((float)Math.Sin(phase) + 0.3f * (float)Math.Sin(phase * 0.5f)) * tremolo * attack * release;
        }

        return Normalize(samples);
    }

    public static float[] CreateDroneShot()
    {
        const float duration = 0.12f;
        var samples = new float[(int)(SampleRate * duration)];
        float phase = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float progress = i / (float)samples.Length;

            phase += TwoPi * Lerp(1500f, 500f, progress) / SampleRate;

            float attack = Math.Min(1f, progress * 30f);
            float release = (1f - progress) * (1f - progress);

            samples[i] = (float)Math.Sin(phase) * attack * release;
        }

        samples = Normalize(samples);

        for (int i = 0; i < samples.Length; i++)
            samples[i] *= DroneShotLevel;

        return samples;
    }

    public static float[] CreateMissile()
    {
        const float duration = 0.6f;
        var samples = new float[(int)(SampleRate * duration)];
        var random = new Random(NoiseSeed);
        float filtered = 0f;
        float phase = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float progress = i / (float)samples.Length;

            float cutoff = Lerp(0.05f, 0.45f, progress);
            filtered += cutoff * ((float)random.NextDouble() * 2f - 1f - filtered);

            phase += TwoPi * Lerp(120f, 420f, progress) / SampleRate;

            float attack = Math.Min(1f, progress * 8f);
            float release = (1f - progress) * (1f - progress);

            samples[i] = (filtered + 0.4f * (float)Math.Sin(phase)) * attack * release;
        }

        return Normalize(samples);
    }

    public static float[] CreateTick()
    {
        const float duration = 0.03f;
        var samples = new float[(int)(SampleRate * duration)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)SampleRate;
            float envelope = (float)Math.Exp(-180f * t);
            samples[i] = (float)Math.Sin(TwoPi * 2400f * t) * envelope * 0.5f;
        }
        return Normalize(samples);
    }

    public static float[] CreateDing()
    {
        const float duration = 0.45f;
        var samples = new float[(int)(SampleRate * duration)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)SampleRate;
            float envelope = (float)Math.Exp(-6f * t);
            samples[i] = ((float)Math.Sin(TwoPi * 1318.5f * t) + 0.6f * (float)Math.Sin(TwoPi * 1975.5f * t)) * envelope;
        }
        return Normalize(samples);
    }

    public static byte[] EncodeWav(float[] samples)
    {
        const short bitsPerSample = 16;
        const short channels = 1;
        const int bytesPerSample = bitsPerSample / 8;

        int dataSize = samples.Length * bytesPerSample;

        using (var stream = new MemoryStream(44 + dataSize))
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write(channels);
            writer.Write(SampleRate);
            writer.Write(SampleRate * channels * bytesPerSample);
            writer.Write((short)(channels * bytesPerSample));
            writer.Write(bitsPerSample);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            foreach (float sample in samples)
            {
                float clamped = Math.Max(-1f, Math.Min(1f, sample));
                writer.Write((short)(clamped * short.MaxValue));
            }

            writer.Flush();
            return stream.ToArray();
        }
    }

    private static float Bell(float t, float frequency, float duration)
    {
        float envelope = (float)Math.Exp(-6f * t / duration);
        return ((float)Math.Sin(TwoPi * frequency * t) + 0.3f * (float)Math.Sin(TwoPi * frequency * 2f * t)) * envelope;
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * t;
    }

    private static float[] Normalize(float[] samples)
    {
        float peak = 0f;
        foreach (float sample in samples)
            peak = Math.Max(peak, Math.Abs(sample));

        if (peak <= 0f)
            return samples;

        for (int i = 0; i < samples.Length; i++)
            samples[i] *= PeakLevel / peak;

        return samples;
    }
}
