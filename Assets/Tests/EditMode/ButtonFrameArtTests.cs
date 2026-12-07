using NUnit.Framework;
using UnityEngine;

public class ButtonFrameArtTests
{
    private static Color32 At(Color32[] px, int x, int y) => px[y * ButtonFrameArt.Width + x];

    [TestCase("btn_cyan")]
    [TestCase("btn_dark")]
    [TestCase("btn_green")]
    [TestCase("btn_gold")]
    public void PlainFrame_NoMetalCaps(string piece)
    {
        Color32[] px = ButtonFrameArt.Paint(piece);
        Assert.AreEqual(ButtonFrameArt.Width * ButtonFrameArt.Height, px.Length);
        Assert.AreEqual(0, At(px, 0, 0).a, "Góc ngoài trong suốt (vát góc)");
        Assert.AreEqual(0, At(px, 2, ButtonFrameArt.Height / 2).a, "Mép ngoài 2 đầu trong suốt — không còn miếng kim loại");
        Assert.AreEqual(255, At(px, ButtonFrameArt.Width / 2, ButtonFrameArt.Height / 2).a, "Ruột đặc");

        foreach (Color32 c in px)
        {
            bool grey = c.a > 200 && Mathf.Abs(c.r - c.g) < 12 && Mathf.Abs(c.g - c.b) < 12 && c.r > 60;
            Assert.IsFalse(grey, "Không còn màu xám kim loại");
        }
    }

    [Test]
    public void Ruột_TrơnMộtMàu_KhôngVạchTrangTrí()
    {
        Color32[] px = ButtonFrameArt.Paint("btn_cyan");
        int y = ButtonFrameArt.Height - 1 - 38;
        Color32 center = At(px, ButtonFrameArt.Width / 2, ButtonFrameArt.Height / 2);
        for (int x = ButtonFrameArt.Width / 2 - 40; x <= ButtonFrameArt.Width / 2 + 40; x++)
            Assert.AreEqual(center, At(px, x, y));
    }

    [Test]
    public void Cyan_SángHơnDark_GreenXanhLá_GoldVàng()
    {
        Color32 Center(string piece) => At(ButtonFrameArt.Paint(piece), ButtonFrameArt.Width / 2, ButtonFrameArt.Height / 2);
        Color32 cyan = Center("btn_cyan");
        Color32 dark = Center("btn_dark");
        Assert.Greater(cyan.b, dark.b + 40, "Nút đang chọn (cyan) phải sáng hơn nút thường (dark)");
        Color32 green = Center("btn_green");
        Assert.Greater(green.g, green.r);
        Assert.Greater(green.g, green.b);
        Color32 gold = Center("btn_gold");
        Assert.Greater(gold.r, gold.b);
    }

    [Test]
    public void SliceBorder_ChứaTrọnGócVát()
    {
        Assert.Greater(ButtonFrameArt.SliceBorderX, ButtonFrameArt.Chamfer + ButtonFrameArt.Inset);
        Assert.Greater(ButtonFrameArt.SliceBorderY, ButtonFrameArt.Chamfer + ButtonFrameArt.Inset);
        Assert.Less(ButtonFrameArt.SliceBorderY * 2, ButtonFrameArt.Height);
    }
}
