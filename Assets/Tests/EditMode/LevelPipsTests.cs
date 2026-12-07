using NUnit.Framework;

public class LevelPipsTests
{
    [TestCase(1, 5, 0, 4)]
    [TestCase(3, 5, 2, 4)]
    [TestCase(5, 5, 4, 4)]
    [TestCase(9, 5, 4, 4)]
    [TestCase(0, 5, 0, 4)]
    [TestCase(1, 20, 0, 8)]
    public void OldUpgradePips(int level, int maxLevel, int filled, int total)
    {
        Assert.AreEqual((filled, total), LevelPips.GetOldUpgradePips(level, maxLevel));
    }

    [TestCase(0, 3, 0, 3)]
    [TestCase(1, 3, 1, 3)]
    [TestCase(2, 3, 2, 3)]
    [TestCase(3, 3, 3, 3)]
    [TestCase(5, 3, 3, 3)]
    [TestCase(-1, 3, 0, 3)]
    public void ItemPips(int level, int maxLevel, int filled, int total)
    {
        Assert.AreEqual((filled, total), LevelPips.GetItemPips(level, maxLevel));
    }
}
