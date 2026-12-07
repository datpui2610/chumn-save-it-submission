using NUnit.Framework;
using UnityEngine;

public class HealthBarStyleTests
{
    private const float LowThreshold = 0.3f;

    [Test]
    public void ShipFill_IsRed()
    {
        Color fill = HealthBarStyle.ShipFillColor;
        Assert.AreEqual(0xFF / 255f, fill.r, 0.01f);
        Assert.AreEqual(0x3B / 255f, fill.g, 0.01f);
        Assert.AreEqual(0x3B / 255f, fill.b, 0.01f);
    }

    [TestCase(0.3f)]
    [TestCase(0f)]
    public void ShipFill_Low_AtOrBelowThreshold(float ratio)
    {
        Assert.IsTrue(HealthBarStyle.IsLow(ratio, LowThreshold));
        Assert.IsFalse(HealthBarStyle.IsLow(0.31f, LowThreshold));
    }

    [TestCase(1f, 0.7f, 0.92f)]
    [TestCase(0.72f, 0.7f, 0.7f)]
    [TestCase(0.5f, 0.8f, 0.8f)]
    public void Trail_FollowsFill(float trail, float fill, float expected)
    {
        Assert.AreEqual(expected, HealthBarStyle.MoveTrail(trail, fill, 0.8f, 0.1f), 0.0001f);
    }

    [TestCase(0f, 0f)]
    [TestCase(0.2f, 0.75f)]
    [TestCase(0.4f, 1f)]
    [TestCase(1f, 1f)]
    [TestCase(-1f, 0f)]
    public void BossBarIntro_GrowsFromCenter(float elapsed, float expected)
    {
        Assert.AreEqual(expected, HealthBarStyle.GetIntroWidth(elapsed, 0.4f), 0.0001f);
    }

    [Test]
    public void BossHpText()
    {
        Assert.AreEqual("9 / 15", BossHealthUI.FormatHp(9, 15, true));
        Assert.AreEqual("BOSS  9 / 15", BossHealthUI.FormatHp(9, 15, false), "chưa chạy Style HUD (không có chữ BOSS riêng)");
    }

    [Test]
    public void WaveAnnouncementTexts()
    {
        Assert.AreEqual(Loc.Format("wave.title", 3), WaveAnnouncementUI.GetTitle(3));
        Assert.AreEqual(Loc.Get("wave.ready"), WaveAnnouncementUI.GetSubtitle(false));
        Assert.AreEqual(Loc.Get("wave.boss"), WaveAnnouncementUI.GetSubtitle(true));
    }
}
