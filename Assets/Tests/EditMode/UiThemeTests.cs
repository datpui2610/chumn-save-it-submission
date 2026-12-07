using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class UiThemeTests
{
    [Test]
    public void Palette_MatchesSpecHex()
    {
        Assert.AreEqual("7FC1DC", ColorUtility.ToHtmlStringRGB(UiPalette.Neon));
        Assert.AreEqual("0F1D30", ColorUtility.ToHtmlStringRGB(UiPalette.PanelFill));
        Assert.AreEqual(0.92f, UiPalette.PanelFill.a, 0.001f);
        Assert.AreEqual("FFD966", ColorUtility.ToHtmlStringRGB(UiPalette.Gold));
        Assert.AreEqual("3FBF6A", ColorUtility.ToHtmlStringRGB(UiPalette.Go));
        Assert.AreEqual("FF4D6A", ColorUtility.ToHtmlStringRGB(UiPalette.Danger));
        Assert.AreEqual("D4745C", ColorUtility.ToHtmlStringRGB(UiPalette.Close));
        Assert.AreEqual("E6FAFF", ColorUtility.ToHtmlStringRGB(UiPalette.Text));
        Assert.AreEqual(0.7f, UiPalette.Backdrop.a, 0.001f);
    }

    [Test]
    public void ShopBackdrop_DarkerThanSharedBackdrop()
    {
        Assert.AreEqual(0.85f, UiPalette.ShopBackdrop.a, 0.001f);
        Assert.AreEqual(0f, UiPalette.ShopBackdrop.r + UiPalette.ShopBackdrop.g + UiPalette.ShopBackdrop.b, 0.001f);
        Assert.AreEqual(0.7f, UiPalette.Backdrop.a, 0.001f);
    }

    [Test]
    public void TypeScale_MatchesSpec()
    {
        Assert.AreEqual(96f, UiPalette.DisplaySize);
        Assert.AreEqual(56f, UiPalette.TitleSize);
        Assert.AreEqual(36f, UiPalette.ButtonSize);
        Assert.AreEqual(28f, UiPalette.BodySize);
        Assert.AreEqual(22f, UiPalette.CaptionSize);
        Assert.AreEqual(0.2f, UiPalette.OutlineWidth);
    }

    [Test]
    public void BarInset_ScalesWithBorderShrink()
    {
        Vector2 inset = UiKitSpec.GetBarInset(106f, 2f);

        Assert.AreEqual(38.69f, inset.x, 0.01f);
        Assert.AreEqual(10.6f, inset.y, 0.01f);
    }

    [TestCase(0.99f, 1f)]
    [TestCase(0.95f, 1f)]
    [TestCase(0.5f, 0.5f)]
    [TestCase(0f, 0f)]
    public void SnapAlpha_MakesNearlyOpaqueSolid_KeepsSoftEdges(float alpha, float expected)
    {
        Assert.AreEqual(expected, UiKitSpec.SnapAlpha(alpha), 0.001f);
    }

    [Test]
    public void KitPanel_InteriorFullyOpaque()
    {
        const string path = "Assets/Art/UI/Kit/panel.png";
        if (!System.IO.File.Exists(path))
            Assert.Ignore("Chưa có UI kit");

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            Assert.IsTrue(texture.LoadImage(System.IO.File.ReadAllBytes(path)));
            Color32 center = texture.GetPixel(texture.width / 2, texture.height / 2);
            Assert.AreEqual(255, center.a, "Chạy Tools > Chumn UI > Apply All UI Style để cắt lại kit");
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void KitPieces_TwelveUnique_InPromptOrder()
    {
        Assert.AreEqual(12, UiKitSpec.PieceNames.Length);
        Assert.AreEqual(12, UiKitSpec.PieceNames.Distinct().Count());
        Assert.AreEqual(UiKitSpec.Columns * UiKitSpec.Rows, UiKitSpec.PieceNames.Length);
        Assert.AreEqual("panel", UiKitSpec.PieceNames[0]);
        Assert.AreEqual("btn_cyan", UiKitSpec.PieceNames[4]);
        Assert.AreEqual("bar", UiKitSpec.PieceNames[8]);
        Assert.AreEqual("divider", UiKitSpec.PieceNames[11]);
    }

    [Test]
    public void CloseAndPause_NotSliced()
    {
        Assert.IsFalse(UiKitSpec.IsSliced("btn_close"));
        Assert.IsFalse(UiKitSpec.IsSliced("btn_pause"));
        Assert.IsTrue(UiKitSpec.IsSliced("panel"));
        Assert.AreEqual(Vector4.zero, UiKitSpec.GetBorder("btn_pause", 80, 80));
    }

    [TestCase(300, 300)]
    [TestCase(400, 60)]
    [TestCase(60, 400)]
    public void SlicedBorders_LeaveStretchableMiddle(int width, int height)
    {
        foreach (string piece in UiKitSpec.PieceNames.Where(UiKitSpec.IsSliced))
        {
            Vector4 b = UiKitSpec.GetBorder(piece, width, height);
            Assert.That(b.x >= 0 && b.y >= 0 && b.z >= 0 && b.w >= 0, piece + ": viền âm");
            Assert.Less(b.x + b.z, width, piece + ": viền trái + phải phải nhỏ hơn chiều ngang");
            Assert.Less(b.y + b.w, height, piece + ": viền dưới + trên phải nhỏ hơn chiều cao");
        }
    }

    [Test]
    public void ButtonBorder_FollowsHeight()
    {
        Vector4 b = UiKitSpec.GetBorder("btn_cyan", 400, 100);
        Assert.AreEqual(45f, b.x);
        Assert.AreEqual(40f, b.y);
        Assert.AreEqual(45f, b.z);
        Assert.AreEqual(40f, b.w);
    }

    [Test]
    public void FallbackFrame_BorderFillAndRoundedCorner()
    {
        Texture2D tex = UiFallbackSprites.CreateFrame(64, 32, 4, 6, Color.red, Color.blue);
        try
        {
            Assert.AreEqual(Color.blue, (Color)tex.GetPixel(32, 16), "giữa = màu trong");
            Assert.AreEqual(Color.red, (Color)tex.GetPixel(32, 1), "mép = màu viền");
            Assert.AreEqual(0f, tex.GetPixel(0, 0).a, 0.001f, "ngoài góc bo = trong suốt");
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }
}
