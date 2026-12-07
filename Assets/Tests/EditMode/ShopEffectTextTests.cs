using NUnit.Framework;

public class ShopEffectTextTests
{
    private GameLanguage before;

    [SetUp]
    public void SetUp() { before = Loc.Current; }

    [TearDown]
    public void TearDown() { Loc.SetLanguage(before); }

    [Test]
    public void NextLevel_StopsAtMax()
    {
        Assert.AreEqual(1, ShopEffectText.NextLevel(0, 3));
        Assert.AreEqual(3, ShopEffectText.NextLevel(2, 3));
        Assert.AreEqual(3, ShopEffectText.NextLevel(3, 3), "Đã tối đa → ghi tác dụng cấp cuối");
    }

    [Test]
    public void Shield_ShowsNextLevelDurationAndCooldown()
    {
        Assert.AreEqual(Loc.Format("shop.effect.shield", 3, 25), ShopEffectText.ForItem(ShopItemId.Shield, 0, 3));
        Assert.AreEqual(Loc.Format("shop.effect.shield", 5, 17), ShopEffectText.ForItem(ShopItemId.Shield, 3, 3));
    }

    [Test]
    public void OtherItems_UseSkillFormulas()
    {
        Assert.AreEqual(Loc.Format("shop.effect.bomb", 40), ShopEffectText.ForItem(ShopItemId.Bomb, 0, 3));
        Assert.AreEqual(Loc.Format("shop.effect.slowtime", 4), ShopEffectText.ForItem(ShopItemId.SlowTime, 1, 3));
        Assert.AreEqual(Loc.Format("shop.effect.missile", 6), ShopEffectText.ForItem(ShopItemId.Missile, 0, 3));
        Assert.AreEqual(Loc.Format("shop.effect.lucky", 4), ShopEffectText.ForItem(ShopItemId.Lucky, 0, 3));
        Assert.AreEqual(Loc.Format("shop.effect.combo", ShopEffectText.FormatNumber(2f)), ShopEffectText.ForItem(ShopItemId.Combo, 1, 3));
        Assert.AreEqual(Loc.Format("shop.effect.autorepair", 5), ShopEffectText.ForItem(ShopItemId.AutoRepair, 0, 3));
        Assert.AreEqual(Loc.Format("shop.effect.coinbonus", 10), ShopEffectText.ForItem(ShopItemId.CoinBonus, 0, 3));
    }

    [Test]
    public void Decimals_FollowLanguage()
    {
        Loc.SetLanguage(GameLanguage.English);
        Assert.AreEqual("1.5", ShopEffectText.FormatNumber(1.5f));
        Assert.AreEqual("40", ShopEffectText.FormatNumber(40f));
        StringAssert.Contains("1.5", ShopEffectText.ForItem(ShopItemId.Drone, 0, 3));

        Loc.SetLanguage(GameLanguage.Vietnamese);
        Assert.AreEqual("1,5", ShopEffectText.FormatNumber(1.5f));
        StringAssert.Contains("1,5", ShopEffectText.ForItem(ShopItemId.Drone, 0, 3));
    }

    [Test]
    public void Upgrades_UseStatSteps_GunByLevel()
    {
        Assert.AreEqual(Loc.Format("shop.effect.attackdamage", 1), ShopEffectText.ForUpgradeStep(ShopUpgradeUI.UpgradeType.AttackDamage, 1f));
        Assert.AreEqual(Loc.Format("shop.effect.attackspeed", 12), ShopEffectText.ForUpgradeStep(ShopUpgradeUI.UpgradeType.AttackSpeed, 12f));
        Assert.AreEqual(Loc.Format("shop.effect.movespeed", 15), ShopEffectText.ForUpgradeStep(ShopUpgradeUI.UpgradeType.MoveSpeed, 15f));
        Assert.AreEqual(Loc.Format("shop.effect.planetrepair", 20), ShopEffectText.ForUpgradeStep(ShopUpgradeUI.UpgradeType.PlanetRepair, 20f));

        Assert.AreEqual(Loc.Get("shop.effect.gun1"), ShopEffectText.ForGun(0));
        Assert.AreEqual(Loc.Get("shop.effect.gun2"), ShopEffectText.ForGun(1));
        Assert.AreEqual(Loc.Get("shop.effect.gun3"), ShopEffectText.ForGun(2));
        Assert.AreEqual(Loc.Get("shop.effect.gun3"), ShopEffectText.ForGun(2));
        Assert.AreEqual(Loc.Get("shop.effect.gun4"), ShopEffectText.ForGun(3));
        Assert.AreEqual(Loc.Get("shop.effect.gun4"), ShopEffectText.ForGun(4), "Súng tối đa → cấp cuối");
    }

    [Test]
    public void English_FitsRowLength()
    {
        Loc.SetLanguage(GameLanguage.English);
        foreach (ShopItemId id in System.Enum.GetValues(typeof(ShopItemId)))
            for (int level = 0; level <= 3; level++)
                Assert.LessOrEqual(ShopEffectText.ForItem(id, level, 3).Length, 28, id + " cấp " + level);
        for (int level = 0; level <= 3; level++)
            Assert.LessOrEqual(ShopEffectText.ForGun(level).Length, 28);
        StringAssert.Contains("right mouse", ShopEffectText.ForGun(0), "Mô tả súng nói rõ chuột phải");
    }
}
