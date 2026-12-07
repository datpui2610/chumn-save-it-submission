using NUnit.Framework;
using UnityEngine;

public class PixelWorldTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void TexelsPerCell_ShipIsFour()
    {
        Assert.AreEqual(4, PixelWorld.GetTexelsPerCell(100f, 2.66f), "Tàu: ô 4 px");
        Assert.AreEqual(2, PixelWorld.GetTexelsPerCell(100f, 5f), "Boss scale 5");
        Assert.AreEqual(11, PixelWorld.GetTexelsPerCell(100f, 1f));
        Assert.AreEqual(19, PixelWorld.GetTexelsPerCell(359.3f, 2f), "Chumn chạy");
        Assert.AreEqual(2, PixelWorld.GetTexelsPerCell(32f, 2f), "Chumn đứng");
        Assert.GreaterOrEqual(PixelWorld.GetTexelsPerCell(100f, 0.01f), 1);
        Assert.AreEqual(4, PixelWorld.GetTexelsPerCell(100f, -2.66f), "Scale âm (lật hình) tính như dương");
    }

    [Test]
    public void TexelsPerCell_PerAxis()
    {
        Assert.AreEqual(new Vector2Int(5, 4), PixelWorld.GetTexelsPerCell(100f, new Vector2(2.3f, 3f)));
    }

    private static Color32[] Noise(int width, int height, int seed)
    {
        var random = new System.Random(seed);
        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 255);
        return pixels;
    }

    [Test]
    public void PixelateRect_MakesEvenGrid()
    {
        Color32[] a = Noise(16, 16, 7);
        PixelArtGrid.PixelateRect(a, 16, 16, new RectInt(0, 0, 16, 16), 4, 4, 8);
        Assert.IsTrue(PixelArtGrid.IsEvenGridRect(a, 16, new RectInt(0, 0, 16, 16), 4, 4));

        Color32[] b = Noise(15, 15, 7);
        PixelArtGrid.PixelateRect(b, 15, 15, new RectInt(0, 0, 15, 15), 3, 5, 8);
        Assert.IsTrue(PixelArtGrid.IsEvenGridRect(b, 15, new RectInt(0, 0, 15, 15), 3, 5), "Ô chữ nhật (scale không đều)");
    }

    [Test]
    public void PixelateRect_KeepsOutside()
    {
        Color32[] pixels = Noise(16, 8, 3);
        Color32[] before = (Color32[])pixels.Clone();

        PixelArtGrid.PixelateRect(pixels, 16, 8, new RectInt(0, 0, 8, 8), 4, 4, 8);

        for (int y = 0; y < 8; y++)
            for (int x = 8; x < 16; x++)
                Assert.AreEqual(before[y * 16 + x], pixels[y * 16 + x], "Pixel ngoài vùng sprite không đổi");
    }

    [Test]
    public void PixelateRect_KeepsTransparency()
    {
        var pixels = new Color32[8 * 4];
        pixels[0] = new Color32(255, 0, 0, 255);
        for (int y = 0; y < 4; y++)
            for (int x = 4; x < 8; x++)
                pixels[y * 8 + x] = new Color32(0, 0, 255, 255);
        pixels[7] = new Color32(0, 0, 0, 0);

        PixelArtGrid.PixelateRect(pixels, 8, 4, new RectInt(0, 0, 8, 4), 4, 4, 8);

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
                Assert.AreEqual(0, pixels[y * 8 + x].a, "Ô gần như trong suốt → trong suốt hẳn");
            for (int x = 4; x < 8; x++)
                Assert.AreEqual(255, pixels[y * 8 + x].a, "Ô gần như đục → đục hẳn");
        }
    }

    [Test]
    public void PixelateRect_IsIdempotent()
    {
        Color32[] once = Noise(16, 16, 11);
        PixelArtGrid.PixelateRect(once, 16, 16, new RectInt(0, 0, 16, 16), 4, 4, 6);
        Color32[] twice = (Color32[])once.Clone();
        PixelArtGrid.PixelateRect(twice, 16, 16, new RectInt(0, 0, 16, 16), 4, 4, 6);

        CollectionAssert.AreEqual(once, twice);
    }

    [Test]
    public void StepTime_QuantizeAlpha_Snap_CellsFor()
    {
        Assert.AreEqual(1f / 12f, PixelFx.StepTime(0.09f, 12f), Tolerance);
        Assert.AreEqual(0f, PixelFx.StepTime(0.05f, 12f), Tolerance);

        Assert.AreEqual(0.5f, PixelFx.QuantizeAlpha(0.74f, 4), Tolerance);
        Assert.AreEqual(1f, PixelFx.QuantizeAlpha(1f, 4), Tolerance);
        Assert.AreEqual(0f, PixelFx.QuantizeAlpha(-1f, 4), Tolerance);

        Vector2 snapped = PixelFx.SnapToCell(new Vector2(0.12f, -0.05f));
        Assert.AreEqual(PixelWorld.CellSize, snapped.x, Tolerance);
        Assert.AreEqual(0f, snapped.y, Tolerance);

        Assert.AreEqual(9, PixelFx.CellsFor(1f));
        Assert.AreEqual(1, PixelFx.CellsFor(0f));
    }

    [Test]
    public void Downsample_TakesCellCenters()
    {
        var red = new Color32(255, 0, 0, 255);
        var blue = new Color32(0, 0, 255, 255);
        var clear = new Color32(0, 0, 0, 0);

        var pixels = new Color32[16];
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                pixels[y * 4 + x] = x < 2 ? red : blue;

        Color32[] cells = PixelArtGrid.Downsample(pixels, 4, 4, 2, 2);
        Assert.AreEqual(4, cells.Length);
        Assert.AreEqual(red, cells[0]);
        Assert.AreEqual(blue, cells[1]);
        Assert.AreEqual(red, cells[2]);
        Assert.AreEqual(blue, cells[3]);

        var faded = new Color32[16];
        for (int i = 0; i < 16; i++) faded[i] = new Color32(255, 255, 255, 100);
        Assert.AreEqual(clear.a, PixelArtGrid.Downsample(faded, 4, 4, 2, 2)[0].a);
    }
}
