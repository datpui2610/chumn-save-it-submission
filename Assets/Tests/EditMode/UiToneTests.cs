using NUnit.Framework;
using UnityEngine;

public class UiToneTests
{
    private static float Saturation(Color c)
    {
        Color.RGBToHSV(c, out _, out float s, out _);
        return s;
    }

    [Test]
    public void NeonCyan_BecomesCalmShipBlue()
    {
        Color neon = new Color32(2, 242, 252, 255);
        Color muted = UiTone.Mute(neon);
        Assert.Less(muted.grayscale, neon.grayscale);
        Assert.Less(Saturation(muted), 0.65f);
        Assert.Greater(muted.b, muted.r);
        Assert.AreEqual(1f, muted.a);
    }

    [Test]
    public void Pink_BecomesBrickRed_WhiteBecomesCream_GlowFades()
    {
        Color brick = UiTone.Mute(new Color32(255, 90, 235, 255));
        Assert.Greater(brick.r, brick.b + 0.2f);

        Color cream = UiTone.Mute(Color.white);
        Assert.Greater(cream.r, cream.b);
        Assert.Greater(cream.grayscale, 0.85f);

        Assert.Less(UiTone.Mute(new Color(0f, 0.4f, 1f, 0.5f)).a, 0.2f);
    }

    [Test]
    public void Palette_NoLongerNeon()
    {
        Assert.Less(Saturation(UiPalette.Neon), 0.5f);
        Assert.Greater(UiPalette.Close.r, UiPalette.Close.b);
        foreach (string piece in new[] { "btn_cyan", "btn_dark", "btn_green", "btn_gold" })
            foreach (Color32 c in ButtonFrameArt.Paint(piece))
                Assert.Less(Mathf.Max(c.r, Mathf.Max(c.g, c.b)), 225, piece + ": viền không chói");
    }
}
