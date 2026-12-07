using NUnit.Framework;

public class ShopItemUITests
{
    [TestCase(0, 3, "shop.buy")]
    [TestCase(1, 3, "shop.upgrade")]
    [TestCase(2, 3, "shop.upgrade")]
    [TestCase(3, 3, "shop.max")]
    public void ButtonLabel(int level, int maxLevel, string key)
    {
        Assert.AreEqual(Loc.Get(key), ShopItemUI.GetButtonLabel(level, maxLevel));
    }

    [Test]
    public void LevelText()
    {
        Assert.AreEqual(Loc.Format("shop.level", 0, 3), ShopItemUI.FormatLevel(0, 3));
        Assert.AreEqual(Loc.Format("shop.level", 2, 3), ShopItemUI.FormatLevel(2, 3));
    }

    [Test]
    public void Vietnamese_NoHardcodedEnglish()
    {
        Assert.AreEqual(GameLanguage.Vietnamese, Loc.Current);
        Assert.AreEqual("MUA", ShopItemUI.GetButtonLabel(0, 3));
        Assert.AreEqual("NÂNG CẤP", ShopItemUI.GetButtonLabel(1, 3));
        Assert.AreEqual("CẤP 2/3", ShopItemUI.FormatLevel(2, 3));
    }

    [Test]
    public void PriceText()
    {
        Assert.AreEqual("120", ShopItemUI.FormatPrice(120, false));
        Assert.AreEqual(Loc.Get("shop.max"), ShopItemUI.FormatPrice(200, true));
    }
}
