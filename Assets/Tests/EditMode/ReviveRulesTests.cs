using NUnit.Framework;

public class ReviveRulesTests
{
    [Test]
    public void StarCost_DoublesOnSecondRevive()
    {
        Assert.AreEqual(30, ReviveRules.GetStarCost(0));
        Assert.AreEqual(60, ReviveRules.GetStarCost(1));
    }

    [Test]
    public void StarRevive_NeedsBalanceAndTurnsLeft()
    {
        Assert.IsTrue(ReviveRules.CanReviveWithStar(0, 30));
        Assert.IsFalse(ReviveRules.CanReviveWithStar(0, 29));
        Assert.IsTrue(ReviveRules.CanReviveWithStar(1, 60));
        Assert.IsFalse(ReviveRules.CanReviveWithStar(1, 59));
        Assert.IsFalse(ReviveRules.CanReviveWithStar(2, 9999), "Tối đa 2 lần mỗi lượt");
    }

    [Test]
    public void AdRevive_OncePerRun()
    {
        Assert.IsTrue(ReviveRules.CanReviveWithAd(0));
        Assert.IsFalse(ReviveRules.CanReviveWithAd(1));
    }

    [Test]
    public void ReviveHealth_IsHalfRoundedUp()
    {
        Assert.AreEqual(50, ReviveRules.GetReviveHealth(100));
        Assert.AreEqual(55, ReviveRules.GetReviveHealth(110));
        Assert.AreEqual(1, ReviveRules.GetReviveHealth(1));
    }

    [Test]
    public void MissingStars_ForLabel()
    {
        Assert.AreEqual(12, ReviveRules.GetMissingStars(0, 18));
        Assert.AreEqual(0, ReviveRules.GetMissingStars(0, 40));
    }
}
