using NUnit.Framework;

public class ShipPassivesTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(0, 0)]
    [TestCase(1, 5)]
    [TestCase(2, 10)]
    [TestCase(3, 15)]
    public void AutoRepair_HealsPerLevel(int level, int expected)
    {
        Assert.AreEqual(expected, ShipPassives.GetAutoRepairAmount(level));
    }

    [TestCase(0, 1f)]
    [TestCase(1, 1.1f)]
    [TestCase(2, 1.2f)]
    [TestCase(3, 1.3f)]
    public void CoinMultiplier_PerLevel(int level, float expected)
    {
        Assert.AreEqual(expected, ShipPassives.GetCoinMultiplier(level), Tolerance);
    }

    [TestCase(10, 3, 13)]
    [TestCase(5, 1, 6)]
    [TestCase(100, 0, 100)]
    public void CoinBonus_AppliedToReward(int reward, int level, int expected)
    {
        Assert.AreEqual(expected, ShipPassives.ApplyCoinBonus(reward, level));
    }
}
