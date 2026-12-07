using NUnit.Framework;

public class HudTextTests
{
    private const float Tolerance = 0.001f;

    [TestCase(0, "0")]
    [TestCase(999, "999")]
    [TestCase(1000, "1,000")]
    [TestCase(1250000, "1,250,000")]
    public void FormatCoins_ThousandsSeparator(int coins, string expected)
    {
        Assert.AreEqual(expected, CoinHudDisplay.FormatCoins(coins));
    }

    [TestCase(100, 30, 70)]
    [TestCase(20, 50, 0)]
    [TestCase(100, 0, 100)]
    public void DisplayedCoins_NeverAboveReal_NeverNegative(int real, int pending, int expected)
    {
        Assert.AreEqual(expected, CoinHudDisplay.GetDisplayedCoins(real, pending));
    }

    [Test]
    public void CoinBump_PeaksMidway_ThenRests()
    {
        Assert.AreEqual(1f, CoinHudDisplay.GetBumpScale(0f), Tolerance);
        Assert.AreEqual(1.15f, CoinHudDisplay.GetBumpScale(0.075f), Tolerance);
        Assert.AreEqual(1f, CoinHudDisplay.GetBumpScale(0.15f), Tolerance);
        Assert.AreEqual(1f, CoinHudDisplay.GetBumpScale(0.3f), Tolerance);
    }

    [Test]
    public void MeteorCount_CurrentSlashTotal()
    {
        Assert.AreEqual("4 / 7", WaveUI.FormatMeteorCount(4, 7));
    }

    [TestCase(0f, "")]
    [TestCase(3.2f, "4")]
    [TestCase(0.01f, "1")]
    public void SkillSeconds_RoundUp_EmptyWhenReady(float remaining, string expected)
    {
        Assert.AreEqual(expected, SkillSlotUI.GetSecondsLabel(remaining));
    }

    [Test]
    public void SkillReadyFlash_FadesIn03Seconds()
    {
        Assert.AreEqual(1f, SkillSlotUI.GetReadyFlashAlpha(0f), Tolerance);
        Assert.AreEqual(0f, SkillSlotUI.GetReadyFlashAlpha(0.3f), Tolerance);
    }

    [Test]
    public void SkillSlot_LockedDimmed_ButStillReadable()
    {
        Assert.AreEqual(1f, SkillSlotUI.GetGroupAlpha(true), Tolerance);
        Assert.AreEqual(SkillSlotUI.LockedAlpha, SkillSlotUI.GetGroupAlpha(false), Tolerance);
        Assert.GreaterOrEqual(SkillSlotUI.LockedAlpha, 0.5f);
    }

    [TestCase(false, false, 1f)]
    [TestCase(true, false, 0.85f)]
    [TestCase(true, true, 1f)]
    public void SkillKeyLabel_AlphaByState(bool owned, bool ready, float expected)
    {
        Assert.AreEqual(expected, SkillSlotUI.GetKeyAlpha(owned, ready), Tolerance);
    }

    [Test]
    public void ShipHitFlash_FadesIn015Seconds()
    {
        Assert.AreEqual(1f, PlanetHealthUI.GetHitFlashAmount(0f), Tolerance);
        Assert.AreEqual(0f, PlanetHealthUI.GetHitFlashAmount(0.15f), Tolerance);
    }

    [Test]
    public void LowHealthVignette_HiddenAbove30Percent()
    {
        foreach (float t in new[] { 0f, 0.3f, 1f, 2.5f, 7f })
            Assert.AreEqual(0f, LowHealthVignette.GetAlpha(0.31f, t, 0.3f), Tolerance, "t = " + t);
    }

    [TestCase(0.3f)]
    [TestCase(0f)]
    public void LowHealthVignette_PulsesAtOrBelow30Percent(float ratio)
    {
        for (int i = 0; i < 50; i++)
        {
            float a = LowHealthVignette.GetAlpha(ratio, i * 0.1f, 0.3f);
            Assert.That(a, Is.InRange(0.15f - Tolerance, 0.45f + Tolerance), "t = " + i * 0.1f);
        }
    }

    [Test]
    public void VignetteTexture_ClearCenter_RedEdges()
    {
        UnityEngine.Texture2D tex = UiFallbackSprites.CreateVignette(64, UnityEngine.Color.red);
        try
        {
            Assert.Less(tex.GetPixel(32, 32).a, 0.01f, "giữa màn trong suốt");
            Assert.Greater(tex.GetPixel(0, 0).a, 0.9f, "góc đậm");
            Assert.Greater(tex.GetPixel(32, 0).a, 0.5f, "giữa cạnh đậm");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    [Test]
    public void VignetteTexture_ThinnerBorder()
    {
        Assert.AreEqual(0.85f, UiFallbackSprites.VignetteInner, 0.0001f);

        UnityEngine.Texture2D tex = UiFallbackSprites.CreateVignette(64, UnityEngine.Color.red);
        try
        {
            Assert.Less(tex.GetPixel(58, 32).a, 0.01f, "81% tâm → mép vẫn trong suốt");
            Assert.Greater(tex.GetPixel(63, 32).a, 0.9f, "sát mép vẫn đậm");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    [TestCase(false, false, 1f)]
    [TestCase(true, false, 0f)]
    [TestCase(false, true, 0f)]
    [TestCase(true, true, 0f)]
    public void WaveHud_HiddenDuringChapterCardOrShop(bool cardPlaying, bool shopOpen, float expected)
    {
        Assert.AreEqual(expected, WaveUI.GetHudAlpha(cardPlaying, shopOpen), 0.0001f);
    }

    [Test]
    public void VignetteTexture_RoundedInnerEdge_CornersDarkerThanEdgeMiddle()
    {
        UnityEngine.Texture2D tex = UiFallbackSprites.CreateVignette(64, UnityEngine.Color.red);
        try
        {
            float nearCorner = tex.GetPixel(60, 60).a;
            float edgeMiddle = tex.GetPixel(60, 32).a;
            Assert.Greater(nearCorner, edgeMiddle + 0.3f, "góc phải đậm hơn giữa cạnh (mép trong bo tròn)");
            Assert.Less(tex.GetPixel(48, 48).a, 0.01f, "vùng chéo 50% vẫn trong suốt");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    [TestCase(0, 0)]
    [TestCase(5, 1)]
    [TestCase(10, 2)]
    [TestCase(20, 3)]
    [TestCase(100, 3)]
    public void CoinFly_CountByAmount(int amount, int expected)
    {
        Assert.AreEqual(expected, CoinFlyEffect.GetCoinCount(amount));
    }

    [Test]
    public void CoinFly_SplitAmount_SumsAndBalances()
    {
        CollectionAssert.AreEqual(new[] { 8, 7, 7 }, CoinFlyEffect.SplitAmount(22, 3));
        CollectionAssert.AreEqual(new[] { 5 }, CoinFlyEffect.SplitAmount(5, 1));
        CollectionAssert.AreEqual(new[] { 5, 5 }, CoinFlyEffect.SplitAmount(10, 2));
    }

    [Test]
    public void CoinFly_Path_StartsAndEndsRight_ArcsUp()
    {
        UnityEngine.Vector2 a = new UnityEngine.Vector2(-300f, -200f);
        UnityEngine.Vector2 b = new UnityEngine.Vector2(700f, 480f);

        Assert.AreEqual(a, CoinFlyEffect.GetFlightPosition(a, b, 0f));
        Assert.AreEqual(b, CoinFlyEffect.GetFlightPosition(a, b, 1f));
        Assert.Greater(CoinFlyEffect.GetFlightPosition(a, b, 0.5f).y, (a.y + b.y) * 0.5f, "Giữa đường phải cong lên");
    }

    [Test]
    public void Gun_Fires_OnlyWhenAllConditionsMet()
    {
        Assert.IsTrue(PlayerGun.ShouldFire(true, 1f, true, false, true));
        Assert.IsFalse(PlayerGun.ShouldFire(true, 1f, true, true, true), "chuột đang trên UI");
        Assert.IsFalse(PlayerGun.ShouldFire(true, 0f, true, false, true), "game đang dừng");
        Assert.IsFalse(PlayerGun.ShouldFire(true, 1f, false, false, true), "chưa mua súng");
        Assert.IsFalse(PlayerGun.ShouldFire(true, 1f, true, false, false), "không giữ chuột");
        Assert.IsFalse(PlayerGun.ShouldFire(false, 1f, true, false, true), "không Playing (Game Over)");
    }

    [Test]
    public void RollToward_CountsUpStepByStep_NeverOvershoots_DropsAtOnce()
    {
        const float frame = 1f / 60f;
        Assert.AreEqual(1, CoinHudDisplay.RollToward(0, 10, frame), "+10 xu: mỗi khung +1");
        Assert.AreEqual(10, CoinHudDisplay.RollToward(9, 10, frame));
        Assert.AreEqual(10, CoinHudDisplay.RollToward(10, 10, frame), "Đã tới đích thì đứng yên");

        int shown = 0, frames = 0;
        while (shown < 1000 && frames < 1000)
        {
            int next = CoinHudDisplay.RollToward(shown, 1000, frame);
            Assert.Greater(next, shown, "Luôn tăng");
            Assert.LessOrEqual(next, 1000, "Không vượt đích");
            shown = next;
            frames++;
        }

        Assert.LessOrEqual(frames * frame, CoinHudDisplay.RollTime + 0.2f, "+1000 xu chạy xong gần RollTime");
        Assert.AreEqual(40, CoinHudDisplay.RollToward(120, 40, frame), "Tiêu xu: về ngay");
        Assert.AreEqual(0, CoinHudDisplay.RollToward(0, 5, 0f), "Game dừng hẳn (dt 0) thì không chạy");
    }
}
