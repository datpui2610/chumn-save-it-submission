using NUnit.Framework;
using UnityEngine;

public class FreeSpinMathTests
{
    [Test]
    public void Pool_IsTheSevenApprovedSkills()
    {
        CollectionAssert.AreEquivalent(new[]
        {
            ShopItemId.Shield, ShopItemId.Bomb, ShopItemId.SlowTime, ShopItemId.Combo, ShopItemId.Lucky,
            ShopItemId.Drone, ShopItemId.Missile,
        }, FreeSpinMath.Pool);
    }

    [TestCase(ShopItemId.Shield, 0, 3, true)]
    [TestCase(ShopItemId.Shield, 2, 3, true)]
    [TestCase(ShopItemId.Shield, 3, 3, false)]
    [TestCase(ShopItemId.Lucky, 1, 3, true)]
    [TestCase(ShopItemId.Drone, 0, 3, true)]
    [TestCase(ShopItemId.Drone, 1, 3, false)]
    [TestCase(ShopItemId.Missile, 2, 3, false)]
    [TestCase(ShopItemId.AutoRepair, 0, 3, false)]
    public void IsCandidate(ShopItemId id, int level, int max, bool expected)
    {
        Assert.AreEqual(expected, FreeSpinMath.IsCandidate(id, level, max));
    }

    [Test]
    public void Rare_OnlyDroneAndMissile()
    {
        Assert.IsTrue(FreeSpinMath.IsRare(ShopItemId.Drone));
        Assert.IsTrue(FreeSpinMath.IsRare(ShopItemId.Missile));
        Assert.IsFalse(FreeSpinMath.IsRare(ShopItemId.Shield));
    }

    [Test]
    public void BuildStrip_WinnerAtStopSlot_ValuesInRange()
    {
        int[] strip = FreeSpinMath.BuildStrip(5, 3, FreeSpinMath.StripLength, FreeSpinMath.WinIndex, new System.Random(7));
        Assert.AreEqual(FreeSpinMath.StripLength, strip.Length);
        Assert.AreEqual(3, strip[FreeSpinMath.WinIndex], "Thẻ dừng dưới vạch = món trúng");
        foreach (int v in strip)
            Assert.That(v, Is.InRange(0, 4));

        int[] single = FreeSpinMath.BuildStrip(1, 0, 10, 6, new System.Random(1));
        CollectionAssert.AreEqual(new int[10], single, "Chỉ 1 món → cả dải là món đó");
    }

    [Test]
    public void Progress_EasesOut_EndsExactly()
    {
        Assert.AreEqual(0f, FreeSpinMath.GetProgress(0f, 3f), 0.0001f);
        Assert.AreEqual(1f, FreeSpinMath.GetProgress(3f, 3f), 0.0001f);
        Assert.AreEqual(1f, FreeSpinMath.GetProgress(9f, 3f), 0.0001f, "Quá giờ vẫn dừng đúng chỗ");
        Assert.Greater(FreeSpinMath.GetProgress(1.5f, 3f), 0.5f, "Nửa thời gian đã đi quá nửa đường (chậm dần về cuối)");
        Assert.Greater(FreeSpinMath.GetProgress(0.3f, 3f) - FreeSpinMath.GetProgress(0f, 3f),
            FreeSpinMath.GetProgress(3f, 3f) - FreeSpinMath.GetProgress(2.7f, 3f), "Đầu nhanh, cuối chậm");
    }

    [TestCase(0f)]
    [TestCase(0.3f)]
    [TestCase(-0.35f)]
    public void ReelPosition_OvershootsThenSettlesOnWinner(float landing)
    {
        float duration = FreeSpinMath.SpinDuration;
        int win = FreeSpinMath.WinIndex;
        Assert.AreEqual(0f, FreeSpinMath.GetReelPosition(0f, duration, win, landing), 0.0001f);
        Assert.AreEqual(win + landing, FreeSpinMath.GetReelPosition(duration, duration, win, landing), 0.0001f, "Dừng đúng chỗ");
        Assert.AreEqual(win + landing, FreeSpinMath.GetReelPosition(duration * 3f, duration, win, landing), 0.0001f);

        float peak = 0f;
        for (int i = 0; i <= 200; i++)
            peak = Mathf.Max(peak, FreeSpinMath.GetReelPosition(duration * i / 200f, duration, win, landing));
        Assert.Greater(peak, win + landing + 0.1f, "Có lố qua rồi trôi ngược về");
        Assert.LessOrEqual(peak, win + landing + FreeSpinMath.Overshoot + 0.001f);
        Assert.AreEqual(win, FreeSpinMath.GetCardUnderMarker(FreeSpinMath.GetReelPosition(duration, duration, win, landing)),
            "Dừng xong vạch nằm trên thẻ trúng");
    }

    [Test]
    public void Landing_StaysInsideWinningCard()
    {
        Assert.Less(FreeSpinMath.MaxLanding, 0.5f, "Chỗ dừng lệch trong thẻ nhưng không sang thẻ bên");
    }

    [Test]
    public void FocusScale_PassingCardGrows()
    {
        Assert.AreEqual(1f + FreeSpinMath.FocusGrow, FreeSpinMath.GetFocusScale(0f), 0.0001f, "Thẻ ngay dưới vạch to nhất");
        Assert.AreEqual(1f, FreeSpinMath.GetFocusScale(0.6f), 0.0001f, "Thẻ xa vạch giữ cỡ");
        Assert.Greater(FreeSpinMath.GetFocusScale(0.2f), 1f);
    }

    [Test]
    public void EdgeAlpha_FadesTowardSides()
    {
        Assert.AreEqual(1f, FreeSpinMath.GetEdgeAlpha(0f), 0.0001f);
        Assert.AreEqual(1f, FreeSpinMath.GetEdgeAlpha(0.5f), 0.0001f);
        Assert.Less(FreeSpinMath.GetEdgeAlpha(0.95f), 0.5f, "Mép mờ");
        Assert.AreEqual(FreeSpinMath.GetEdgeAlpha(-0.8f), FreeSpinMath.GetEdgeAlpha(0.8f), 0.0001f, "Hai bên như nhau");
    }

    [Test]
    public void Punch_BigThenSettles()
    {
        Assert.Greater(FreeSpinMath.GetPunchScale(0f), 1.4f, "Chữ / thẻ trúng đập to");
        Assert.AreEqual(1f, FreeSpinMath.GetPunchScale(1f), 0.0001f, "Rồi về cỡ thường");
        Assert.AreEqual(1f, FreeSpinMath.GetPunchScale(-1f), 0.0001f);
    }

    [Test]
    public void Intro_CardsSlideInBeforeSpin()
    {
        Assert.Greater(FreeSpinMath.GetIntroSlide(0f), 300f, "Thẻ bắt đầu từ bên phải");
        Assert.AreEqual(0f, FreeSpinMath.GetIntroSlide(FreeSpinMath.IntroDuration), 0.0001f, "Trượt vào đúng chỗ rồi mới quay");
        Assert.AreEqual(FreeSpinMath.IntroDuration + FreeSpinMath.SpinDuration, FreeSpinMath.TotalSpinTime, 0.0001f);
    }

    [Test]
    public void StripOffset_PutsWinnerUnderMarker()
    {
        float step = 220f;
        float end = FreeSpinMath.GetStripOffset(1f, FreeSpinMath.WinIndex, step);
        Assert.AreEqual(-FreeSpinMath.WinIndex * step, end, 0.001f);
        Assert.AreEqual(FreeSpinMath.WinIndex, FreeSpinMath.GetCardUnderMarker(end, step));
        Assert.AreEqual(0, FreeSpinMath.GetCardUnderMarker(0f, step));
        Assert.AreEqual(2, FreeSpinMath.GetCardUnderMarker(-2.4f * step, step));
    }
}
