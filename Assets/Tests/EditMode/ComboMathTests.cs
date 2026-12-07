using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class ComboMathTests
{
    [TestCase(4, 3, 1f)]
    [TestCase(5, 3, 1.5f)]
    [TestCase(9, 3, 1.5f)]
    [TestCase(10, 3, 2f)]
    [TestCase(19, 3, 2f)]
    [TestCase(20, 3, 3f)]
    [TestCase(25, 1, 1.5f)]
    [TestCase(25, 2, 2f)]
    [TestCase(25, 0, 1f)]
    [TestCase(12, 1, 1.5f)]
    public void GetMultiplier_TierCappedByLevel(int combo, int level, float expected)
    {
        Assert.AreEqual(expected, ComboTracker.GetMultiplier(combo, level), 0.0001f);
    }

    [Test]
    public void ShouldExpire_AtThreeSeconds()
    {
        Assert.IsFalse(ComboTracker.ShouldExpire(2.9f));
        Assert.IsTrue(ComboTracker.ShouldExpire(3f));
    }

    [Test]
    public void CoinOrder_BonusThenComboThenDouble()
    {
        Assert.AreEqual(44, ComboTracker.ApplyMultipliers(ShipPassives.ApplyCoinBonus(10, 1), 2f, 2f));
    }

    [Test]
    public void NewItems_AtEndOfEnum_WithSpecPrices()
    {
        var ids = (ShopItemId[])System.Enum.GetValues(typeof(ShopItemId));
        Assert.AreEqual(ShopItemId.Combo, ids[ids.Length - 2], "Combo thêm ở cuối enum (giá đã lưu của món cũ giữ nguyên)");
        Assert.AreEqual(ShopItemId.Lucky, ids[ids.Length - 1]);

        ShopItemDef[] items = ShopCatalog.CreateDefaultItems();
        ShopItemDef combo = System.Array.Find(items, i => i.id == ShopItemId.Combo);
        ShopItemDef lucky = System.Array.Find(items, i => i.id == ShopItemId.Lucky);
        Assert.IsNotNull(combo, "Thiếu món COMBO");
        Assert.IsNotNull(lucky, "Thiếu món LUCKY");

        CollectionAssert.AreEqual(new[] { 100, 150, 200 }, new[] { 0, 1, 2 }.Select(l => ShopCatalog.GetCost(combo.baseCost, combo.costIncrease, l)).ToArray());
        CollectionAssert.AreEqual(new[] { 120, 180, 240 }, new[] { 0, 1, 2 }.Select(l => ShopCatalog.GetCost(lucky.baseCost, lucky.costIncrease, l)).ToArray());
        Assert.AreEqual(3, combo.maxLevel);
        Assert.AreEqual(3, lucky.maxLevel);
        Assert.AreEqual("COMBO", combo.displayName);
        Assert.AreEqual("LUCKY", lucky.displayName);
        Assert.AreEqual("Chain kills for more coins", combo.description);
        Assert.AreEqual("Meteors may drop items", lucky.description);
    }

    [Test]
    public void ComboUI_Format()
    {
        Assert.AreEqual(Loc.Format("hud.combo", 12, "2"), ComboUI.Format(12, 2f));
        Assert.AreEqual(Loc.Format("hud.combo", 5, "1.5"), ComboUI.Format(5, 1.5f));
        Assert.AreEqual(Loc.Format("hud.combo", 2, "1"), ComboUI.Format(2, 1f));
        Assert.AreEqual(Loc.Format("hud.combo", 25, "3"), ComboUI.Format(25, 3f));
    }

    [Test]
    public void ComboUI_ColorByTier()
    {
        Assert.AreEqual(UiPalette.Text, ComboUI.GetColor(1f));
        Assert.AreEqual(UiPalette.Gold, ComboUI.GetColor(1.5f));
        Assert.AreEqual(new Color(1f, 0.6f, 0.2f, 1f), ComboUI.GetColor(2f));
        Assert.AreEqual(new Color(1f, 0.35f, 0.2f, 1f), ComboUI.GetColor(3f));
    }

    [Test]
    public void ComboUI_Punch()
    {
        Assert.AreEqual(1.25f, ComboUI.GetPunchScale(0f), 0.0001f);
        Assert.AreEqual(1f, ComboUI.GetPunchScale(0.15f), 0.0001f);
        Assert.AreEqual(1f, ComboUI.GetPunchScale(1f), 0.0001f);
    }

    [Test]
    public void DoublerUI_Format_RoundsUp()
    {
        Assert.AreEqual(Loc.Format("hud.doubler", 7), CoinDoublerUI.Format(6.1f));
        Assert.AreEqual(Loc.Format("hud.doubler", 10), CoinDoublerUI.Format(10f));
        Assert.AreEqual(Loc.Format("hud.doubler", 1), CoinDoublerUI.Format(0.2f));
    }

    [Test]
    public void Doubler_ActivateTwice_StaysTenSeconds()
    {
        var go = new GameObject("Doubler");
        CoinDoubler doubler = go.AddComponent<CoinDoubler>();

        Assert.IsFalse(doubler.IsActive);
        Assert.AreEqual(1f, doubler.Factor);

        doubler.Activate();
        doubler.Activate();

        Assert.AreEqual(10f, doubler.Remaining, 0.0001f, "Nhặt lại → đặt về 10 giây, không cộng dồn");
        Assert.IsTrue(doubler.IsActive);
        Assert.AreEqual(2f, doubler.Factor);

        Object.DestroyImmediate(go);
    }
}
