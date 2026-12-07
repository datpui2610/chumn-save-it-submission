using NUnit.Framework;

public class GameOverSequenceTests
{
    [Test]
    public void CountUp_StartsAtZero_EndsAtTarget()
    {
        Assert.AreEqual(0, GameOverSequence.GetCountUpValue(12, 0f));
        Assert.AreEqual(0, GameOverSequence.GetCountUpValue(12, -1f));
        Assert.AreEqual(6, GameOverSequence.GetCountUpValue(12, 0.3f));
        Assert.AreEqual(12, GameOverSequence.GetCountUpValue(12, 0.6f));
        Assert.AreEqual(12, GameOverSequence.GetCountUpValue(12, 5f));
    }

    [Test]
    public void Buttons_ReadyOnlyAfterOneSecond()
    {
        Assert.IsFalse(GameOverSequence.AreButtonsReady(0.99f));
        Assert.IsTrue(GameOverSequence.AreButtonsReady(1f));
    }

    [Test]
    public void BadgeScale_PopsThenRests()
    {
        Assert.AreEqual(1f, GameOverSequence.GetBadgeScale(0f), 0.001f);
        Assert.AreEqual(1.25f, GameOverSequence.GetBadgeScale(0.15f), 0.001f);
        Assert.AreEqual(1f, GameOverSequence.GetBadgeScale(0.3f), 0.001f);
        Assert.AreEqual(1f, GameOverSequence.GetBadgeScale(5f), 0.001f);
    }

    [Test]
    public void TitleOffset_DropsToZero_NeverBelowHome()
    {
        Assert.AreEqual(GameOverSequence.TitleDropHeight, GameOverSequence.GetTitleOffset(0f), 0.001f);
        Assert.AreEqual(0f, GameOverSequence.GetTitleOffset(GameOverSequence.TitleDuration), 0.001f);
        Assert.AreEqual(0f, GameOverSequence.GetTitleOffset(5f), 0.001f);

        for (float t = 0f; t < GameOverSequence.TitleDuration; t += 0.01f)
            Assert.GreaterOrEqual(GameOverSequence.GetTitleOffset(t), -0.001f, "Chữ không được rơi lố xuống dưới vị trí gốc");
    }

    [Test]
    public void SparkleScale_TwinklesWithoutGoingNegative()
    {
        Assert.AreEqual(1f, GameOverSequence.GetSparkleScale(0f, 1), 0.001f);
        Assert.AreEqual(0f, GameOverSequence.GetSparkleScale(0f, 3), 0.001f);
    }

    [Test]
    public void FormatBest_UsesFixedCopy()
    {
        Assert.AreEqual(Loc.Format("stats.best", 12), GameOverSequence.FormatBest(12));
    }
}
