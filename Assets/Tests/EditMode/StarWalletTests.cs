using NUnit.Framework;

public class StarWalletTests
{
    [SetUp]
    public void SetUp() { GameSave.ClearAll(); }

    [TearDown]
    public void TearDown() { GameSave.ClearAll(); }

    [Test]
    public void Add_And_TrySpend()
    {
        StarWallet.Add(100);
        Assert.IsTrue(StarWallet.TrySpend(30));
        Assert.AreEqual(70, StarWallet.Balance);

        Assert.IsFalse(StarWallet.TrySpend(71));
        Assert.AreEqual(70, StarWallet.Balance);

        Assert.IsTrue(StarWallet.TrySpend(70));
        Assert.AreEqual(0, StarWallet.Balance, "Không được âm");

        Assert.IsFalse(StarWallet.TrySpend(-5));

        StarWallet.Add(0);
        StarWallet.Add(-9);
        Assert.AreEqual(0, StarWallet.Balance);
    }

    [Test]
    public void GetNewMilestones()
    {
        Assert.AreEqual(2, StarWallet.GetNewMilestones(0, 25));
        Assert.AreEqual(0, StarWallet.GetNewMilestones(20, 25));
        Assert.AreEqual(1, StarWallet.GetNewMilestones(20, 30));
        Assert.AreEqual(0, StarWallet.GetNewMilestones(0, 9));
        Assert.AreEqual(0, StarWallet.GetNewMilestones(30, 10));
    }

    [Test]
    public void AwardMilestones_OnlyOnce()
    {
        Assert.AreEqual(100, StarWallet.AwardMilestones(25));
        Assert.AreEqual(100, StarWallet.Balance);

        Assert.AreEqual(0, StarWallet.AwardMilestones(25));
        Assert.AreEqual(50, StarWallet.AwardMilestones(30));
        Assert.AreEqual(150, StarWallet.Balance);
        Assert.AreEqual(0, StarWallet.AwardMilestones(5));
    }

    [Test]
    public void FormatBalance_UsesOrbitronGlyphs()
    {
        Assert.AreEqual(Loc.Format("common.star_balance", 0), StarWallet.FormatBalance(0));
        Assert.AreEqual(Loc.Format("common.star_balance", 120), StarWallet.FormatBalance(120));
    }

    [Test]
    public void WaveReward_NormalAndBoss()
    {
        Assert.AreEqual(2, StarWallet.GetWaveReward(false));
        Assert.AreEqual(5, StarWallet.GetWaveReward(true));
    }
}
