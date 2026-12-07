using NUnit.Framework;

public class ShipWearTests
{
    [TestCase(100, 100, 0f)]
    [TestCase(30, 100, 0f)]
    [TestCase(15, 100, 0.5f)]
    [TestCase(0, 100, 1f)]
    [TestCase(-5, 100, 1f)]
    public void Wear_FromHealth(int hp, int max, float expected)
    {
        Assert.AreEqual(expected, ShipWear.GetWear(hp, max), 0.001f);
    }

    [Test]
    public void Marks_NoneWithoutWear_TwoMorePerLevel()
    {
        int Shown(float wear)
        {
            int n = 0;
            for (int k = 0; k < ShipWear.Levels * ShipWear.MarksPerLevel; k++)
                if (ShipWear.IsMarkShown(ShipWear.GetMarkAppearAt(k), wear)) n++;
            return n;
        }

        Assert.AreEqual(0, Shown(0f), "Chưa hỏng thì không có vết cháy");
        for (int level = 1; level <= ShipWear.Levels; level++)
            Assert.AreEqual(level * ShipWear.MarksPerLevel, Shown(level / (float)ShipWear.Levels));
    }

    [Test]
    public void Streak_WideHead_TaperedTail()
    {
        Assert.AreEqual(3f, ShipWear.GetStreakHalfWidth(0.15f, 3f), 0.001f);
        Assert.Less(ShipWear.GetStreakHalfWidth(0.6f, 3f), 2f);
        Assert.AreEqual(0f, ShipWear.GetStreakHalfWidth(1f, 3f), 0.001f);
        Assert.AreEqual(0f, ShipWear.GetStreakHalfWidth(1.2f, 3f));
    }

    [Test]
    public void Smoke_OnlyWhenWorn_ThickerWhenWorse()
    {
        Assert.AreEqual(0f, ShipWear.GetSmokeRate(0f));
        Assert.Greater(ShipWear.GetSmokeRate(0.3f), 0f);
        Assert.Greater(ShipWear.GetSmokeRate(1f), ShipWear.GetSmokeRate(0.3f));
    }

    [Test]
    public void Level_Quantized_SoTextureRebuildsRarely()
    {
        Assert.AreEqual(0, ShipWear.GetLevel(0f));
        Assert.AreEqual(ShipWear.Levels, ShipWear.GetLevel(1f));
        Assert.AreEqual(ShipWear.GetLevel(0.51f), ShipWear.GetLevel(0.55f), "Đổi chút máu không vẽ lại");
    }
}
