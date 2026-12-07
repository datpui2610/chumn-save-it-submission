using NUnit.Framework;

public class Wave1CoinTests
{
    private const int Wave1Meteors = 5;

    private static int CoinsForRolls(int[] rolls)
    {
        int small = 0, coins = 0;
        foreach (int roll in rolls)
        {
            bool isSmall = MeteorSpawner.IsWave1Small(roll, small);
            if (isSmall) small++;
            coins += MeteorHealth.GetCoinReward(isSmall ? MeteorType.Type.Small : MeteorType.Type.Normal);
        }
        return coins;
    }

    [Test]
    public void AllRollsSmall_StillAtLeast40Coins()
    {
        var rolls = new int[Wave1Meteors];
        Assert.AreEqual(40, CoinsForRolls(rolls), "Xấu nhất: 2 nhỏ + 3 thường = 40 xu");
    }

    [Test]
    public void AllRollsNormal_50Coins()
    {
        var rolls = new[] { 99, 99, 99, 99, 99 };
        Assert.AreEqual(50, CoinsForRolls(rolls));
    }

    [TestCase(0, 0, true)]
    [TestCase(69, 1, true)]
    [TestCase(0, 2, false)]
    [TestCase(70, 0, false)]
    public void IsWave1Small(int roll, int smallSoFar, bool expected)
    {
        Assert.AreEqual(expected, MeteorSpawner.IsWave1Small(roll, smallSoFar));
    }
}
