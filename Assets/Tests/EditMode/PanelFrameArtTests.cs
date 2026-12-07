using NUnit.Framework;
using UnityEngine;

public class PanelFrameArtTests
{
    private static Color32 At(Color32[] px, int x, int y) => px[y * PanelFrameArt.Width + x];

    [Test]
    public void SameSizeAsOldKitPanel()
    {
        Assert.AreEqual(398, PanelFrameArt.Width);
        Assert.AreEqual(354, PanelFrameArt.Height);
        Assert.AreEqual(PanelFrameArt.Width * PanelFrameArt.Height, PanelFrameArt.Paint().Length);
    }

    [Test]
    public void CornersTransparent_CenterNavy_EdgesNeon()
    {
        Color32[] px = PanelFrameArt.Paint();
        Assert.AreEqual(0, At(px, 0, 0).a, "Góc ngoài trong suốt (vát góc, không còn miếng kim loại)");
        Assert.AreEqual(0, At(px, 4, PanelFrameArt.Height / 2).a, "Mép ngoài trong suốt");

        Color32 center = At(px, PanelFrameArt.Width / 2, PanelFrameArt.Height / 2);
        Assert.AreEqual(255, center.a);
        Assert.Less(center.r, 20);
        Assert.Greater(center.b, center.g, "Ruột xanh navy như khung cũ");

        bool neon = false;
        for (int x = 0; x < 80; x++)
        {
            Color32 c = At(px, x, PanelFrameArt.Height / 2);
            if (c.a > 200 && c.b > 170 && c.b > c.r + 60) neon = true;
        }
        Assert.IsTrue(neon, "Có viền xanh thân tàu");

        foreach (Color32 c in px)
        {
            bool grey = c.a > 200 && Mathf.Abs(c.r - c.g) < 12 && Mathf.Abs(c.g - c.b) < 12 && c.r > 60;
            Assert.IsFalse(grey, "Không còn miếng kim loại xám");
        }
    }

    [Test]
    public void Symmetric()
    {
        Color32[] px = PanelFrameArt.Paint();
        for (int y = 0; y < PanelFrameArt.Height; y += 17)
            for (int x = 0; x < PanelFrameArt.Width / 2; x += 13)
                Assert.AreEqual(At(px, x, y), At(px, PanelFrameArt.Width - 1 - x, y));
    }
}
