using NUnit.Framework;
using UnityEngine;

public class RunFrameSheetTests
{
    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    private static readonly Color32 Solid = new Color32(200, 100, 50, 255);
    private const byte Threshold = 128;

    private static Color32[] Blank(int width, int height)
    {
        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Clear;
        return pixels;
    }

    private static void Fill(Color32[] pixels, int width, int xMin, int yMin, int xMax, int yMax)
    {
        for (int y = yMin; y < yMax; y++)
        {
            for (int x = xMin; x < xMax; x++)
                pixels[y * width + x] = Solid;
        }
    }

    [TestCase((byte)0, (byte)0)]
    [TestCase((byte)40, (byte)0)]
    [TestCase((byte)127, (byte)0)]
    [TestCase((byte)128, (byte)255)]
    [TestCase((byte)255, (byte)255)]
    public void RemoveSoftGlow_MakesEveryPixelClearOrSolid(byte alpha, byte expected)
    {
        Color32[] result = RunFrameSheet.RemoveSoftGlow(new[] { new Color32(10, 20, 30, alpha) }, Threshold);

        Assert.AreEqual(expected, result[0].a);
    }

    [Test]
    public void RemoveSoftGlow_KeepsColorOfSolidPixels()
    {
        Color32[] result = RunFrameSheet.RemoveSoftGlow(new[] { new Color32(10, 20, 30, 200) }, Threshold);

        Assert.AreEqual(10, result[0].r);
        Assert.AreEqual(20, result[0].g);
        Assert.AreEqual(30, result[0].b);
    }

    [Test]
    public void OpaqueBounds_OnlyLooksInsideArea()
    {
        Color32[] pixels = Blank(10, 10);
        Fill(pixels, 10, 2, 3, 5, 7);
        Fill(pixels, 10, 8, 8, 10, 10);

        RectInt bounds = RunFrameSheet.GetOpaqueBounds(pixels, 10, new RectInt(0, 0, 7, 8), Threshold);

        Assert.AreEqual(new RectInt(2, 3, 3, 4), bounds);
    }

    [Test]
    public void OpaqueBounds_EmptyArea_HasZeroWidth()
    {
        RectInt bounds = RunFrameSheet.GetOpaqueBounds(Blank(4, 4), 4, new RectInt(0, 0, 4, 4), Threshold);

        Assert.AreEqual(0, bounds.width);
    }

    [Test]
    public void HelmetCenter_IgnoresLegsBelow()
    {
        Color32[] pixels = Blank(20, 20);
        Fill(pixels, 20, 10, 16, 15, 20);
        Fill(pixels, 20, 1, 0, 15, 16);

        int center = RunFrameSheet.GetHelmetCenterX(pixels, 20, new RectInt(1, 0, 14, 20), 0.2f, Threshold);

        Assert.AreEqual(12, center);
    }

    [Test]
    public void CopyAligned_PutsHelmetAtCanvasCenter_AndFeetAtBottom()
    {
        Color32[] pixels = Blank(20, 20);
        Fill(pixels, 20, 6, 5, 11, 12);
        var bounds = new RectInt(6, 5, 5, 7);

        Color32[] canvas = RunFrameSheet.CopyAligned(pixels, 20, bounds, 8, 16, 10);

        Assert.AreEqual(255, canvas[0 * 16 + 8].a, "Chân phải nằm sát đáy canvas");
        Assert.AreEqual(255, canvas[0 * 16 + 6].a, "Mép trái hình");
        Assert.AreEqual(255, canvas[0 * 16 + 10].a, "Mép phải hình");
        Assert.AreEqual(0, canvas[0 * 16 + 5].a, "Ngoài mép trái phải trong suốt");
        Assert.AreEqual(0, canvas[0 * 16 + 11].a, "Ngoài mép phải phải trong suốt");
        Assert.AreEqual(255, canvas[6 * 16 + 8].a, "Đỉnh hình");
        Assert.AreEqual(0, canvas[7 * 16 + 8].a, "Trên đỉnh hình phải trong suốt");
    }

    [Test]
    public void CopyAligned_IgnoresPixelsOutsideBounds()
    {
        Color32[] pixels = Blank(20, 20);
        Fill(pixels, 20, 6, 5, 11, 12);
        Fill(pixels, 20, 14, 5, 16, 7);

        Color32[] canvas = RunFrameSheet.CopyAligned(pixels, 20, new RectInt(6, 5, 5, 7), 8, 20, 10);

        int expectedOpaque = 5 * 7;
        int opaque = 0;
        foreach (Color32 p in canvas)
        {
            if (p.a > 0) opaque++;
        }

        Assert.AreEqual(expectedOpaque, opaque);
    }

    [Test]
    public void CopyAligned_CanvasSmallerThanFrame_DoesNotThrow()
    {
        Color32[] pixels = Blank(20, 20);
        Fill(pixels, 20, 2, 2, 18, 18);

        Assert.DoesNotThrow(() => RunFrameSheet.CopyAligned(pixels, 20, new RectInt(2, 2, 16, 16), 10, 4, 4));
    }

    [Test]
    public void PixelsPerUnit_KeepsWorldHeight()
    {
        float ppu = RunFrameSheet.GetPixelsPerUnit(300, 1.5f, 2f);

        Assert.AreEqual(1.5f, 300f / ppu * 2f, 0.001f);
    }

    [Test]
    public void CanvasHeight_PutsFeetAtRequestedDistanceBelowPivot()
    {
        const float ppu = 360f;
        const float scale = 2f;
        const float feet = 0.94f;

        int height = RunFrameSheet.GetCanvasHeight(ppu, feet, scale);

        Assert.AreEqual(feet, height / 2f / ppu * scale, 0.01f);
        Assert.AreEqual(0, height % 4, "Chia hết cho 4 để Unity nén được ảnh");
    }

    [TestCase(1, 4)]
    [TestCase(4, 4)]
    [TestCase(5, 8)]
    [TestCase(336, 336)]
    public void RoundUpToMultipleOfFour(int value, int expected)
    {
        Assert.AreEqual(expected, RunFrameSheet.RoundUpToMultipleOfFour(value));
    }
}
