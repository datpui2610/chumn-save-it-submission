using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkinTests
{
    private SkinSettings[] all;

    private SkinSettings Skin(string id) { return all.First(s => s.skinId == id); }

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        all = SkinSettings.CreateDefaults();
    }

    [TearDown]
    public void TearDown() { GameSave.ClearAll(); }

    [Test]
    public void Defaults_OneFreeDefaultPerTarget_UniqueIds()
    {
        foreach (SkinTarget target in new[] { SkinTarget.Chumn, SkinTarget.Ship })
        {
            SkinSettings[] mine = all.Where(s => s.target == target).ToArray();
            Assert.AreEqual(1, mine.Count(s => s.isDefault), target + ": đúng 1 skin mặc định");
            Assert.AreEqual(0, mine.First(s => s.isDefault).price);
            CollectionAssert.AreEqual(new[] { 100, 150, 250 }, mine.Where(s => !s.isDefault).Select(s => s.price).ToArray());
        }

        Assert.AreEqual(all.Length, all.Select(s => s.skinId).Distinct().Count(), "skinId không được trùng");

        foreach (SkinSettings s in all)
        {
            foreach (char c in s.displayName)
                Assert.IsTrue((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ', s.skinId + ": ký tự không có trong Orbitron: " + c);
        }
    }

    [TestCase("chumn_ember", "NINJA")]
    [TestCase("chumn_mint", "KNIGHT")]
    [TestCase("chumn_violet", "ROBOT")]
    [TestCase("ship_ember", "MILITARY")]
    [TestCase("ship_ocean", "FUTURE")]
    [TestCase("ship_gold", "ROYAL")]
    public void DefaultNames_MatchThemes(string id, string name)
    {
        Assert.AreEqual(name, Skin(id).displayName);
    }

    [Test]
    public void UsesArt_NeedsArtForItsTarget()
    {
        var controller = new AnimatorOverrideController();
        Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        try
        {
            Assert.IsFalse(SkinApplier.UsesArt(null));

            SkinSettings classic = Skin("chumn_default");
            classic.chumnController = controller;
            Assert.IsFalse(SkinApplier.UsesArt(classic), "Skin mặc định không đổi gì");

            SkinSettings ninja = Skin("chumn_ember");
            Assert.IsFalse(SkinApplier.UsesArt(ninja), "Chưa có ảnh → đổi màu như cũ");
            ninja.shipSprite = sprite;
            Assert.IsFalse(SkinApplier.UsesArt(ninja), "Skin Chumn cần controller, không cần sprite tàu");
            ninja.chumnController = controller;
            Assert.IsTrue(SkinApplier.UsesArt(ninja));

            SkinSettings military = Skin("ship_ember");
            military.chumnController = controller;
            Assert.IsFalse(SkinApplier.UsesArt(military), "Skin tàu cần sprite tàu");
            military.shipSprite = sprite;
            Assert.IsTrue(SkinApplier.UsesArt(military));
        }
        finally
        {
            Object.DestroyImmediate(controller);
            Object.DestroyImmediate(sprite);
        }
    }

    [Test]
    public void PreviewMaterial_ArtSkinKeepsOwnColors()
    {
        var controller = new AnimatorOverrideController();
        try
        {
            SkinSettings ninja = Skin("chumn_ember");
            Assert.IsNotNull(SkinPanel.GetPreviewMaterial(ninja), "Chưa có hình → xem trước đổi màu như cũ");

            ninja.chumnController = controller;
            Assert.IsNull(SkinPanel.GetPreviewMaterial(ninja), "Có hình riêng → không đổi màu thêm");
            Assert.IsNull(SkinPanel.GetPreviewMaterial(Skin("chumn_default")), "Mặc định giữ material gốc");
        }
        finally
        {
            Object.DestroyImmediate(controller);
        }
    }

    [Test]
    public void UnlockAll_OwnsEverySkin_KeepsStarsAndEquipped()
    {
        StarWallet.Add(30);

        Assert.AreEqual(6, SkinManager.UnlockAll(all), "6 skin mua được");
        Assert.IsTrue(all.All(SkinManager.Owns), "Sở hữu mọi skin");
        Assert.AreEqual(30, StarWallet.Balance, "Không trừ STAR");
        Assert.AreEqual("chumn_default", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId, "Không tự đổi skin đang mặc");
        Assert.AreEqual(0, SkinManager.UnlockAll(all), "Chạy lại: không có gì mới");
        Assert.AreEqual(0, SkinManager.UnlockAll(null));
    }

    [Test]
    public void OldEquippedId_StillResolves()
    {
        StarWallet.Add(100);
        SkinSettings ninja = Skin("chumn_ember");
        Assert.IsTrue(SkinManager.Buy(ninja));
        Assert.IsTrue(SkinManager.Equip(ninja));

        SkinSettings equipped = SkinManager.GetEquipped(SkinTarget.Chumn, SkinSettings.CreateDefaults());
        Assert.AreEqual("chumn_ember", equipped.skinId);
        Assert.AreEqual("NINJA", equipped.displayName);
    }

    [Test]
    public void DefaultSkin_AlwaysOwned_AndEquippedByDefault()
    {
        Assert.IsTrue(SkinManager.Owns(Skin("chumn_default")));
        Assert.AreEqual("chumn_default", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId);
        Assert.AreEqual("ship_default", SkinManager.GetEquipped(SkinTarget.Ship, all).skinId);
    }

    [Test]
    public void Buy_DeductsStars_ThenOwns()
    {
        StarWallet.Add(300);

        Assert.IsTrue(SkinManager.Buy(Skin("chumn_ember")));
        Assert.AreEqual(200, StarWallet.Balance);
        Assert.IsTrue(SkinManager.Owns(Skin("chumn_ember")));

        Assert.IsFalse(SkinManager.Buy(Skin("chumn_ember")), "Không mua lại");
        Assert.AreEqual(200, StarWallet.Balance, "Không trừ lần 2");
    }

    [Test]
    public void Buy_WithExactStars_LeavesZero()
    {
        StarWallet.Add(100);
        Assert.IsTrue(SkinManager.Buy(Skin("chumn_ember")));
        Assert.AreEqual(0, StarWallet.Balance);
    }

    [Test]
    public void Buy_NotEnough_Fails()
    {
        StarWallet.Add(99);

        Assert.IsFalse(SkinManager.Buy(Skin("chumn_ember")));
        Assert.IsFalse(SkinManager.Owns(Skin("chumn_ember")));
        Assert.AreEqual(99, StarWallet.Balance);
    }

    [Test]
    public void Equip_RequiresOwnership()
    {
        Assert.IsFalse(SkinManager.Equip(Skin("chumn_ember")));

        StarWallet.Add(100);
        SkinManager.Buy(Skin("chumn_ember"));

        Assert.IsTrue(SkinManager.Equip(Skin("chumn_ember")));
        Assert.AreEqual("chumn_ember", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId);
    }

    [Test]
    public void OneEquippedPerTarget()
    {
        StarWallet.Add(100);
        SkinManager.Buy(Skin("ship_ember"));
        SkinManager.Equip(Skin("ship_ember"));

        Assert.AreEqual("ship_ember", SkinManager.GetEquipped(SkinTarget.Ship, all).skinId);
        Assert.AreEqual("chumn_default", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId);
    }

    [Test]
    public void MissingOrForeignId_FallsBackToDefault()
    {
        string key = GameSave.Key("SkinEquipped_Chumn");

        PlayerPrefs.SetString(key, "deleted_id");
        Assert.AreEqual("chumn_default", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId);

        PlayerPrefs.SetString(key, "ship_ember");
        Assert.AreEqual("chumn_default", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId);

        PlayerPrefs.SetString(key, "chumn_violet");
        Assert.AreEqual("chumn_default", SkinManager.GetEquipped(SkinTarget.Chumn, all).skinId);
    }
}
