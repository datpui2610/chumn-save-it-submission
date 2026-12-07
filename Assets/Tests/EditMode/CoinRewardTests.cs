using NUnit.Framework;

public class CoinRewardTests
{
    [TestCase(MeteorType.Type.Small, 5)]
    [TestCase(MeteorType.Type.Normal, 10)]
    [TestCase(MeteorType.Type.Big, 20)]
    [TestCase(MeteorType.Type.Boss, 100)]
    public void CoinReward_PerType(MeteorType.Type type, int expected)
    {
        Assert.AreEqual(expected, MeteorHealth.GetCoinReward(type));
    }
}
