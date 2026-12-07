using System.Linq;
using NUnit.Framework;

public class ShopCatalogTests
{
    [TestCase(120, 40, 0, 120)]
    [TestCase(120, 40, 1, 160)]
    [TestCase(120, 40, 2, 200)]
    [TestCase(60, 30, 0, 60)]
    [TestCase(60, 30, 1, 90)]
    [TestCase(60, 30, 2, 120)]
    [TestCase(80, 40, 0, 80)]
    [TestCase(80, 40, 1, 120)]
    [TestCase(80, 40, 2, 160)]
    public void Cost_PerLevel(int baseCost, int costIncrease, int currentLevel, int expected)
    {
        Assert.AreEqual(expected, ShopCatalog.GetCost(baseCost, costIncrease, currentLevel));
    }

    [TestCase(0, 3, 120, 120, true)]
    [TestCase(0, 3, 119, 120, false)]
    [TestCase(3, 3, 999, 200, false)]
    public void CanBuy(int level, int maxLevel, int coins, int cost, bool expected)
    {
        Assert.AreEqual(expected, ShopCatalog.CanBuy(level, maxLevel, coins, cost));
    }

    [TestCase(ShopItemId.Shield, 120, 40)]
    [TestCase(ShopItemId.AutoRepair, 60, 30)]
    [TestCase(ShopItemId.CoinBonus, 80, 40)]
    [TestCase(ShopItemId.Bomb, 150, 50)]
    [TestCase(ShopItemId.SlowTime, 130, 40)]
    [TestCase(ShopItemId.Drone, 200, 100)]
    [TestCase(ShopItemId.Missile, 180, 80)]
    public void DefaultItems_MatchSpec(ShopItemId id, int baseCost, int costIncrease)
    {
        ShopItemDef def = ShopCatalog.CreateDefaultItems().Single(d => d.id == id);

        Assert.AreEqual(3, def.maxLevel, "maxLevel");
        Assert.AreEqual(baseCost, def.baseCost, "baseCost");
        Assert.AreEqual(costIncrease, def.costIncrease, "costIncrease");
        Assert.IsFalse(string.IsNullOrEmpty(def.displayName), "displayName");
        Assert.IsFalse(string.IsNullOrEmpty(def.description), "description");
    }

    [Test]
    public void DefaultItems_HaveNineDistinctIds()
    {
        ShopItemDef[] items = ShopCatalog.CreateDefaultItems();

        Assert.AreEqual(9, items.Length);
        Assert.AreEqual(9, items.Select(d => d.id).Distinct().Count());
    }

    [Test]
    public void ItemIds_KeepTheirNumbers()
    {
        Assert.AreEqual(0, (int)ShopItemId.Shield);
        Assert.AreEqual(1, (int)ShopItemId.AutoRepair);
        Assert.AreEqual(2, (int)ShopItemId.CoinBonus);
        Assert.AreEqual(3, (int)ShopItemId.Bomb);
        Assert.AreEqual(4, (int)ShopItemId.SlowTime);
        Assert.AreEqual(5, (int)ShopItemId.Drone);
        Assert.AreEqual(6, (int)ShopItemId.Missile);
        Assert.AreEqual(7, (int)ShopItemId.Combo);
        Assert.AreEqual(8, (int)ShopItemId.Lucky);
    }
}
