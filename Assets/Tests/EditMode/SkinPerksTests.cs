using NUnit.Framework;

public class SkinPerksTests
{
    [TestCase("ship_ember", SkinPerk.ShipExtraHealth)]
    [TestCase("ship_ocean", SkinPerk.FreeUpgradeEvery5)]
    [TestCase("ship_gold", SkinPerk.CoinsPerWave)]
    [TestCase("chumn_ember", SkinPerk.MoveSpeed)]
    [TestCase("chumn_mint", SkinPerk.SlashDamage)]
    [TestCase("chumn_violet", SkinPerk.StartWithGun)]
    [TestCase("chumn_default", SkinPerk.None)]
    [TestCase("ship_default", SkinPerk.None)]
    [TestCase("", SkinPerk.None)]
    [TestCase(null, SkinPerk.None)]
    public void For_MapsSkinIdToPerk(string skinId, SkinPerk expected)
    {
        Assert.AreEqual(expected, SkinPerks.For(skinId));
    }

    [Test]
    public void Numbers_MatchApprovedDesign()
    {
        Assert.AreEqual(10, SkinPerks.ExtraShipHealth);
        Assert.AreEqual(5, SkinPerks.FreeUpgradeEvery);
        Assert.AreEqual(20, SkinPerks.CoinsPerWave);
        Assert.AreEqual(1, SkinPerks.SlashBonus);
        Assert.AreEqual(1.1f, SkinPerks.MoveSpeedMultiplier, 0.0001f);
    }

    [TestCase(5, true)]
    [TestCase(10, true)]
    [TestCase(25, true)]
    [TestCase(0, false)]
    [TestCase(4, false)]
    [TestCase(6, false)]
    public void IsFreeUpgradeWave_EveryFifthWave(int wave, bool expected)
    {
        Assert.AreEqual(expected, SkinPerks.IsFreeUpgradeWave(wave));
    }

    [Test]
    public void PickFreeUpgrade_OnlyAvailable_NoneWhenAllMaxed()
    {
        bool[] some = { false, true, false, true };
        Assert.AreEqual(1, SkinPerks.PickFreeUpgrade(some, 0f));
        Assert.AreEqual(3, SkinPerks.PickFreeUpgrade(some, 0.99f));
        Assert.AreEqual(3, SkinPerks.PickFreeUpgrade(some, 1f));
        Assert.AreEqual(-1, SkinPerks.PickFreeUpgrade(new[] { false, false }, 0.5f), "Mọi món đã tối đa → không nâng gì");
        Assert.AreEqual(-1, SkinPerks.PickFreeUpgrade(null, 0.5f));
    }

    [Test]
    public void EverySkin_HasPerkDescription_InBothLanguages()
    {
        LocTable table = LocTable.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>(Loc.TablePath).text);
        foreach (SkinSettings skin in SkinSettings.CreateDefaults())
        {
            string key = SkinPerks.DescriptionKey(skin.skinId);
            Assert.AreEqual("skin." + skin.skinId + ".perk", key);
            foreach (GameLanguage language in new[] { GameLanguage.English, GameLanguage.Vietnamese })
            {
                Assert.IsTrue(table.TryGet(key, language, out string text) && !string.IsNullOrEmpty(text), key + " thiếu bản " + language);
            }
        }
    }
}
