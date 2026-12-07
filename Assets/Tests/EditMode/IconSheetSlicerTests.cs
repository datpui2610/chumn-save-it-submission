using NUnit.Framework;
using UnityEngine;

public class IconSheetSlicerTests
{
    private const int Width = 40;
    private const int Height = 30;
    private const int Columns = 4;
    private const int Rows = 3;
    private const int Cell = 10;
    private const byte Threshold = 16;
    private const int MinSize = 4;

    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    private static readonly Color32 Solid = new Color32(255, 255, 255, 255);

    private static Color32[] NewSheet()
    {
        var pixels = new Color32[Width * Height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Clear;
        return pixels;
    }

    private static void Fill(Color32[] pixels, int x, int y, int w, int h)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                pixels[py * Width + px] = Solid;
    }

    private static Vector2Int CellOrigin(int index)
    {
        int column = index % Columns;
        int rowFromTop = index / Columns;
        return new Vector2Int(column * Cell, (Rows - 1 - rowFromTop) * Cell);
    }

    private static RectInt[] Slice(Color32[] pixels)
    {
        return IconSheetSlicer.SliceGrid(pixels, Width, Height, Columns, Rows, Threshold, MinSize);
    }

    [Test]
    public void TwelveSquares_TopRowFirst_LeftToRight()
    {
        Color32[] pixels = NewSheet();
        for (int i = 0; i < 12; i++)
        {
            Vector2Int o = CellOrigin(i);
            Fill(pixels, o.x + 2, o.y + 2, 6, 6);
        }

        RectInt[] rects = Slice(pixels);

        Assert.AreEqual(12, rects.Length);
        Assert.AreEqual(new RectInt(2, 22, 6, 6), rects[0], "ô trên-trái");
        Assert.AreEqual(new RectInt(32, 22, 6, 6), rects[3], "ô trên-phải");
        Assert.AreEqual(new RectInt(32, 2, 6, 6), rects[11], "ô dưới-phải");
    }

    [Test]
    public void DetachedPart_MergesIntoItsCell()
    {
        Color32[] pixels = NewSheet();
        Vector2Int o = CellOrigin(0);
        Fill(pixels, o.x + 1, o.y + 1, 5, 5);
        Fill(pixels, o.x + 7, o.y + 7, 2, 2);

        RectInt[] rects = Slice(pixels);

        Assert.AreEqual(new RectInt(o.x + 1, o.y + 1, 8, 8), rects[0]);
    }

    [Test]
    public void NoiseSpeck_Ignored()
    {
        Color32[] pixels = NewSheet();
        Vector2Int o = CellOrigin(5);
        Fill(pixels, o.x + 2, o.y + 2, 6, 6);
        Fill(pixels, o.x + 9, o.y + 9, 1, 1);

        RectInt[] rects = Slice(pixels);

        Assert.AreEqual(new RectInt(o.x + 2, o.y + 2, 6, 6), rects[5]);
    }

    [Test]
    public void EmptyCell_HasZeroWidth()
    {
        Color32[] pixels = NewSheet();
        Vector2Int o = CellOrigin(0);
        Fill(pixels, o.x + 2, o.y + 2, 6, 6);

        RectInt[] rects = Slice(pixels);

        Assert.AreEqual(0, rects[7].width);
        Assert.Greater(rects[0].width, 0);
    }

    [Test]
    public void RowWithExactlyFourPieces_AssignedLeftToRight_EvenIfNotInTheirColumns()
    {
        Color32[] pixels = NewSheet();
        int y = CellOrigin(8).y + 3;
        Fill(pixels, 1, y, 14, 4);
        Fill(pixels, 18, y, 4, 4);
        Fill(pixels, 24, y, 4, 4);
        Fill(pixels, 32, y, 6, 4);

        RectInt[] rects = Slice(pixels);

        Assert.AreEqual(new RectInt(1, y, 14, 4), rects[8], "thanh");
        Assert.AreEqual(new RectInt(18, y, 4, 4), rects[9], "nút X");
        Assert.AreEqual(new RectInt(24, y, 4, 4), rects[10], "nút II");
        Assert.AreEqual(new RectInt(32, y, 6, 4), rects[11], "gạch ngang");
    }

    [Test]
    public void HasTransparency()
    {
        var opaque = new Color32[16];
        for (int i = 0; i < opaque.Length; i++) opaque[i] = Solid;
        Assert.IsFalse(IconSheetSlicer.HasTransparency(opaque, Threshold), "ảnh nền đặc (ChatGPT trả nền trắng)");

        opaque[3] = Clear;
        Assert.IsTrue(IconSheetSlicer.HasTransparency(opaque, Threshold));
    }
}
