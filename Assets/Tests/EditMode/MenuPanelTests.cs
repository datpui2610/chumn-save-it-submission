using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class MenuPanelTests
{
    private static readonly string AllowedMarks = " <>-/:+!'.";

    [SetUp]
    public void SetUp() { GameSave.ClearAll(); }

    [TearDown]
    public void TearDown() { GameSave.ClearAll(); }

    private static bool IsOrbitron(string text)
    {
        return text.All(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || AllowedMarks.IndexOf(c) >= 0);
    }

    [Test]
    public void ChapterCardState_FollowsProgress()
    {
        Assert.AreEqual(ChapterCardState.Open, ChapterSelectPanel.GetCardState(0));
        Assert.AreEqual(ChapterCardState.Locked, ChapterSelectPanel.GetCardState(1));

        ChapterProgress.MarkCompleted(0);

        Assert.AreEqual(ChapterCardState.Completed, ChapterSelectPanel.GetCardState(0));
        Assert.AreEqual(ChapterCardState.Open, ChapterSelectPanel.GetCardState(1));
    }

    [Test]
    public void ChapterStatusText()
    {
        Assert.AreEqual(Loc.Format("chapters.status.unlock", 1), ChapterSelectPanel.GetStatusText(ChapterCardState.Locked, 1));
        Assert.AreEqual(Loc.Get("chapters.status.play"), ChapterSelectPanel.GetStatusText(ChapterCardState.Open, 0));
        Assert.AreEqual(Loc.Get("chapters.status.done"), ChapterSelectPanel.GetStatusText(ChapterCardState.Completed, 0));
        StringAssert.Contains("\n", ChapterSelectPanel.GetStatusText(ChapterCardState.Locked, 1), "Điều kiện mở khóa 2 hàng cho vừa thẻ");
    }

    [Test]
    public void GetChapterSceneName()
    {
        Assert.AreEqual("Intro", MainMenuManager.GetChapterSceneName(0, false, true));
        Assert.AreEqual("Game", MainMenuManager.GetChapterSceneName(0, true, true));
        Assert.AreEqual("Game", MainMenuManager.GetChapterSceneName(1, false, true), "Chương 2 không chiếu Intro");
        Assert.AreEqual("Game", MainMenuManager.GetChapterSceneName(0, false, false));
    }

    [Test]
    public void SkinCardState_Matrix()
    {
        SkinSettings[] all = SkinSettings.CreateDefaults();
        SkinSettings classic = all.First(s => s.skinId == "chumn_default");
        SkinSettings ember = all.First(s => s.skinId == "chumn_ember");

        Assert.AreEqual(SkinCardState.Equipped, SkinPanel.GetCardState(classic, classic, 0));
        Assert.AreEqual(SkinCardState.Buyable, SkinPanel.GetCardState(ember, classic, 100));
        Assert.AreEqual(SkinCardState.TooExpensive, SkinPanel.GetCardState(ember, classic, 99));

        StarWallet.Add(100);
        SkinManager.Buy(ember);
        Assert.AreEqual(SkinCardState.Owned, SkinPanel.GetCardState(ember, classic, 0));
        Assert.AreEqual(SkinCardState.Equipped, SkinPanel.GetCardState(ember, ember, 0));
    }

    [Test]
    public void SkinPriceText()
    {
        Assert.AreEqual(Loc.Get("skins.equipped"), SkinPanel.GetPriceText(SkinCardState.Equipped, 100));
        Assert.AreEqual(Loc.Get("skins.equip"), SkinPanel.GetPriceText(SkinCardState.Owned, 100));
        Assert.AreEqual("100", SkinPanel.GetPriceText(SkinCardState.Buyable, 100));
        Assert.AreEqual("300", SkinPanel.GetPriceText(SkinCardState.TooExpensive, 300));
    }

    [Test]
    public void SkinDetailAction_LabelAndInteractable()
    {
        Assert.AreEqual(Loc.Get("skins.buy"), SkinPanel.GetActionLabel(SkinCardState.Buyable, 100, 150));
        Assert.AreEqual(Loc.Format("skins.need", 250), SkinPanel.GetActionLabel(SkinCardState.TooExpensive, 300, 50));
        Assert.AreEqual(Loc.Get("skins.equip"), SkinPanel.GetActionLabel(SkinCardState.Owned, 100, 0));
        Assert.AreEqual(Loc.Get("skins.equipped"), SkinPanel.GetActionLabel(SkinCardState.Equipped, 100, 0));

        Assert.IsTrue(SkinPanel.IsActionInteractable(SkinCardState.Buyable));
        Assert.IsTrue(SkinPanel.IsActionInteractable(SkinCardState.Owned));
        Assert.IsFalse(SkinPanel.IsActionInteractable(SkinCardState.TooExpensive));
        Assert.IsFalse(SkinPanel.IsActionInteractable(SkinCardState.Equipped));
    }

    [Test]
    public void SkinDetailPreview_ShipWide_ChumnTall()
    {
        Rect ship = SkinPanel.GetDetailPreviewBox(SkinTarget.Ship);
        Rect chumn = SkinPanel.GetDetailPreviewBox(SkinTarget.Chumn);
        Assert.AreEqual(new Vector2(760f, 240f), ship.size, "Tàu dài nằm ngang, to (góp ý của thầy)");
        Assert.AreEqual(new Vector2(300f, 260f), chumn.size);
    }
}
