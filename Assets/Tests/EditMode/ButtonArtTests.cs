using NUnit.Framework;
using UnityEngine;

public class ButtonArtTests
{
    private static Color32 Original(int x, int y)
    {
        return new Color32((byte)(x * 10), (byte)(y * 10), 200, 255);
    }

    [Test]
    public void EraseWithColumn_CopiesSourceColumn_OnlyInArea()
    {
        const int width = 6, height = 4;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = Original(x, y);

        pixels[1 * width + 3] = new Color32(255, 255, 255, 255);

        ButtonArt.EraseWithColumn(pixels, width, 2, 4, 1, 2, 0);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inArea = x >= 2 && x <= 4 && y >= 1 && y <= 2;
                Color32 expected = inArea ? Original(0, y) : Original(x, y);
                Assert.AreEqual(expected, pixels[y * width + x], "Ô (" + x + ", " + y + ")" + (inArea ? " trong vùng xóa = màu cột nguồn cùng hàng" : " ngoài vùng giữ nguyên"));
            }
        }
    }

    [Test]
    public void EraseWithColumn_ClampsAreaToImage()
    {
        const int width = 3, height = 2;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = Original(x, y);

        Assert.DoesNotThrow(() => ButtonArt.EraseWithColumn(pixels, width, 1, 10, -5, 10, 0), "Vùng vượt ảnh không được lỗi");
        Assert.AreEqual(Original(0, 1), pixels[1 * width + 2]);
    }

    [Test]
    public void FitInto_PlacesArtInsideTargetRect_RestTransparent()
    {
        const int artWidth = 8, artHeight = 4;
        var art = new Color32[artWidth * artHeight];
        var red = new Color32(220, 30, 30, 255);
        for (int y = 1; y <= 2; y++)
            for (int x = 2; x <= 5; x++)
                art[y * artWidth + x] = red;

        const int canvasWidth = 20, canvasHeight = 10;
        var target = new RectInt(4, 3, 12, 4);
        Color32[] canvas = ButtonArt.FitInto(art, artWidth, new RectInt(2, 1, 4, 2), canvasWidth, canvasHeight, target);

        Assert.AreEqual(canvasWidth * canvasHeight, canvas.Length);
        for (int y = 0; y < canvasHeight; y++)
        {
            for (int x = 0; x < canvasWidth; x++)
            {
                Color32 c = canvas[y * canvasWidth + x];
                if (target.Contains(new Vector2Int(x, y)))
                {
                    Assert.AreEqual(255, c.a, "Trong khung đích phải có hình (" + x + ", " + y + ")");
                    Assert.AreEqual(red.r, c.r, 1, "Giữ màu ảnh gốc");
                }
                else
                {
                    Assert.AreEqual(0, c.a, "Ngoài khung đích phải trong suốt (" + x + ", " + y + ")");
                }
            }
        }
    }

    [Test]
    public void FitInto_EmptyArt_GivesTransparentCanvas()
    {
        Color32[] canvas = ButtonArt.FitInto(new Color32[4], 2, new RectInt(), 6, 3, new RectInt(1, 1, 4, 1));
        Assert.AreEqual(18, canvas.Length);
        foreach (Color32 c in canvas)
            Assert.AreEqual(0, c.a);
    }

    [Test]
    public void EraseWithRowBlend_BlendsBetweenNeighboursOutsideArea_OnlyInArea()
    {
        var pixels = new Color32[12];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(9, 9, 9, 255);
        pixels[0] = new Color32(0, 0, 0, 255);
        pixels[5] = new Color32(250, 250, 250, 255);

        ButtonArt.EraseWithRowBlend(pixels, 6, 1, 4, 0, 0);

        Assert.AreEqual(50, pixels[1].r);
        Assert.AreEqual(100, pixels[2].r);
        Assert.AreEqual(150, pixels[3].r);
        Assert.AreEqual(200, pixels[4].r);
        Assert.AreEqual(0, pixels[0].r, "Ngoài vùng giữ nguyên");
        Assert.AreEqual(250, pixels[5].r);
        for (int x = 0; x < 6; x++)
            Assert.AreEqual(9, pixels[6 + x].r, "Hàng ngoài vùng giữ nguyên");
    }

    [Test]
    public void EraseWithRowBlend_AtImageEdge_UsesTheOtherNeighbour()
    {
        var pixels = new Color32[4];
        pixels[0] = new Color32(9, 9, 9, 255);
        pixels[1] = new Color32(9, 9, 9, 255);
        pixels[2] = new Color32(9, 9, 9, 255);
        pixels[3] = new Color32(120, 60, 30, 255);

        ButtonArt.EraseWithRowBlend(pixels, 4, -5, 2, 0, 3);

        for (int x = 0; x < 3; x++)
            Assert.AreEqual(new Color32(120, 60, 30, 255), pixels[x], "Mép trái ra ngoài ảnh → lấy màu bên phải");
    }

    [Test]
    public void EraseWithBoundaryBlend_LinearBackground_RestoredExactly()
    {
        const int width = 6, height = 5;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color32((byte)(10 * x + 20 * y), (byte)(5 * x), (byte)(30 * y), 255);

        for (int y = 1; y <= 3; y++)
            for (int x = 1; x <= 4; x++)
                pixels[y * width + x] = new Color32(250, 250, 250, 255);

        ButtonArt.EraseWithBoundaryBlend(pixels, width, 1, 4, 1, 3);

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                Assert.AreEqual(new Color32((byte)(10 * x + 20 * y), (byte)(5 * x), (byte)(30 * y), 255), pixels[y * width + x], "(" + x + ", " + y + ")");
    }

    [Test]
    public void EraseWithBoundaryBlend_AreaTouchesImageEdge_FallsBackToRowBlend()
    {
        var pixels = new Color32[8];
        pixels[0] = new Color32(0, 0, 0, 255);
        pixels[1] = new Color32(9, 9, 9, 255);
        pixels[2] = new Color32(9, 9, 9, 255);
        pixels[3] = new Color32(90, 90, 90, 255);
        var expected = (Color32[])pixels.Clone();
        ButtonArt.EraseWithRowBlend(expected, 4, 1, 2, 0, 0);

        ButtonArt.EraseWithBoundaryBlend(pixels, 4, 1, 2, 0, 0);

        CollectionAssert.AreEqual(expected, pixels);
    }
}
