using NUnit.Framework;

public class WaveFormulaTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(1, 5)]
    [TestCase(5, 9)]
    [TestCase(10, 14)]
    public void MeteorCount_PerWave(int wave, int expected)
    {
        Assert.AreEqual(expected, WaveManager.GetMeteorCount(wave, 5, 1));
    }

    [TestCase(1, 1.5f)]
    [TestCase(5, 1.18f)]
    [TestCase(10, 0.78f)]
    [TestCase(13, 0.54f)]
    [TestCase(14, 0.5f)]
    [TestCase(20, 0.5f)]
    public void SpawnInterval_PerWave(int wave, float expected)
    {
        Assert.AreEqual(expected, WaveManager.GetSpawnInterval(wave, 1.5f, 0.08f, 0.5f), Tolerance);
    }

    [TestCase(5, true)]
    [TestCase(10, true)]
    [TestCase(15, true)]
    [TestCase(1, false)]
    [TestCase(4, false)]
    [TestCase(6, false)]
    public void BossWave_EveryFiveWaves(int wave, bool expected)
    {
        Assert.AreEqual(expected, WaveManager.IsBossWaveNumber(wave, 5));
    }

    [Test]
    public void BossWave_DisabledWhenIntervalZero()
    {
        Assert.IsFalse(WaveManager.IsBossWaveNumber(5, 0));
    }
}
