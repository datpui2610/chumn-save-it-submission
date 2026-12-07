using System;
using System.Linq;
using NUnit.Framework;

public class SfxSynthTests
{
    private static readonly Func<float[]>[] Sounds = { SfxSynth.CreateExplosion, SfxSynth.CreatePurchase, SfxSynth.CreateShield, SfxSynth.CreateBomb, SfxSynth.CreateSlowTime, SfxSynth.CreateDroneShot, SfxSynth.CreateMissile };

    private static float Peak(float[] samples, int from, int to)
    {
        float peak = 0f;
        for (int i = from; i < to; i++)
            peak = Math.Max(peak, Math.Abs(samples[i]));

        return peak;
    }

    [Test]
    public void Sounds_AreAudible_AndNeverClip()
    {
        foreach (Func<float[]> create in Sounds)
        {
            float[] samples = create();
            Assert.Greater(samples.Length, SfxSynth.SampleRate / 20, "Âm quá ngắn");
            float peak = Peak(samples, 0, samples.Length);
            Assert.Greater(peak, 0.3f, "Âm quá nhỏ");
            Assert.LessOrEqual(peak, 1f, "Âm bị méo");
        }
    }

    [Test]
    public void Sounds_FadeOutAtTheEnd()
    {
        foreach (Func<float[]> create in Sounds)
        {
            float[] samples = create();
            int tail = samples.Length / 10;
            Assert.Less(Peak(samples, samples.Length - tail, samples.Length), 0.1f, "Cuối âm chưa tắt");
        }
    }

    [Test]
    public void Explosion_IsRepeatable()
    {
        CollectionAssert.AreEqual(SfxSynth.CreateExplosion(), SfxSynth.CreateExplosion());
    }

    [Test]
    public void EncodeWav_WritesPcm16Mono()
    {
        byte[] wav = SfxSynth.EncodeWav(new[] { 0f, 1f, -1f });

        Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
        Assert.AreEqual(1, BitConverter.ToInt16(wav, 22), "Mono");
        Assert.AreEqual(SfxSynth.SampleRate, BitConverter.ToInt32(wav, 24));
        Assert.AreEqual(16, BitConverter.ToInt16(wav, 34), "16 bit");
        Assert.AreEqual(6, BitConverter.ToInt32(wav, 40), "3 mẫu × 2 byte");
        Assert.AreEqual(44 + 6, wav.Length);
        Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(wav, 46));
        Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(wav, 48));
    }
}
