using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PixelArtGridTests
{
    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    private static Color32[] MakeCellImage(int width, int height, float cellSize, float offset, out Color32[] cellColors, out int columns)
    {
        var random = new System.Random(2610);
        columns = Mathf.CeilToInt((width - offset) / cellSize) + 1;
        cellColors = new Color32[columns];
        for (int i = 0; i < columns; i++)
            cellColors[i] = new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 255);

        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = cellColors[Mathf.FloorToInt((x - offset) / cellSize) + 1];
        }

        return pixels;
    }

    private static float[] SpikeTrain(int length, float period, float offset)
    {
        var edges = new float[length];
        for (float x = offset; x < length; x += period)
            edges[Mathf.RoundToInt(x) % length] += 1f;
        return edges;
    }

    [Test]
    public void FindGrid_FindsTheExactCellSize()
    {
        PixelArtGrid.GridFit fit = PixelArtGrid.FindGrid(SpikeTrain(2172, 4f, 2f));

        Assert.AreEqual(4f, fit.period, 0.003f, "Đỉnh phải chọn đúng ngọn, sai 0.003 qua 500 ô đã lệch 1.5 px");
        Assert.AreEqual(2f, fit.offset, 0.2f);
    }

    [Test]
    public void FindGrid_PrefersTheWholeCellOverItsHalf()
    {
        PixelArtGrid.GridFit fit = PixelArtGrid.FindGrid(SpikeTrain(1600, 8f, 3f));

        Assert.AreEqual(8f, fit.period, 0.01f);
    }

    [Test]
    public void GridAndSampling_RecoverEveryCellOfAnUnevenImage()
    {
        const int width = 400;
        const int height = 24;
        Color32[] pixels = MakeCellImage(width, height, 3.9f, 1.5f, out Color32[] expected, out int expectedColumns);

        PixelArtGrid.GridFit gridX = PixelArtGrid.FindGrid(PixelArtGrid.ColumnEdges(pixels, width, height));
        var gridY = new PixelArtGrid.GridFit { period = height + 1f, offset = 0f };
        Color32[] cells = PixelArtGrid.SampleCells(pixels, width, height, gridX, gridY, out int columns, out int rows);

        Assert.AreEqual(3.9f, gridX.period, 0.02f);
        Assert.AreEqual(2, rows);
        int compared = 0;
        int matched = 0;
        for (int i = 1; i < expectedColumns - 1 && i < columns - 1; i++)
        {
            Color32 got = cells[columns + i];
            Color32 want = expected[i];
            compared++;
            if (got.r == want.r && got.g == want.g && got.b == want.b)
                matched++;
        }

        Assert.GreaterOrEqual(compared, expectedColumns - 3, "Phải tìm đủ số ô");
        Assert.AreEqual(compared, matched, "Ô nào cũng phải ra đúng màu gốc");
    }

    [Test]
    public void SampleCells_IgnoresTheBlurredEdgeOfACell()
    {
        var red = new Color32(200, 20, 20, 255);
        var blur = new Color32(120, 120, 120, 255);
        var pixels = new Color32[64];
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
                pixels[y * 8 + x] = x == 0 || y == 0 || x == 7 || y == 7 ? blur : red;
        }

        var grid = new PixelArtGrid.GridFit { period = 8f, offset = 0f };
        Color32[] cells = PixelArtGrid.SampleCells(pixels, 8, 8, grid, grid, out int columns, out _);

        Assert.AreEqual((Color32)red, cells[columns + 1], "Ô số 1 (ô 0 nằm ngoài ảnh) phải lấy màu giữa ô");
    }

    [Test]
    public void SampleCells_MakesEachCellFullyOpaqueOrFullyClear()
    {
        var grid = new PixelArtGrid.GridFit { period = 4f, offset = 0f };

        var pixels = new Color32[8 * 4];
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
                pixels[y * 8 + x] = new Color32(50, 60, 70, 200);
        }
        pixels[1 * 8 + 5] = new Color32(50, 60, 70, 255);

        Color32[] cells = PixelArtGrid.SampleCells(pixels, 8, 4, grid, grid, out int columns, out _);

        Assert.AreEqual(255, cells[columns + 1].a, "Ô đủ đặc → đặc hẳn");
        Assert.AreEqual(0, cells[columns + 2].a, "Ô phần lớn trong suốt → trong suốt hẳn");
    }

    [Test]
    public void ReducePalette_LimitsColorsAndKeepsClearCellsClear()
    {
        var random = new System.Random(7);
        var cells = new Color32[300];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = i % 5 == 0
                ? Clear
                : new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 255);
        }

        Color32[] reduced = PixelArtGrid.ReducePalette(cells, 8);
        Color32[] again = PixelArtGrid.ReducePalette(cells, 8);

        var colors = new HashSet<int>();
        for (int i = 0; i < reduced.Length; i++)
        {
            Assert.AreEqual(cells[i].a, reduced[i].a, "Không được đổi ô trong suốt / ô đặc");
            Assert.AreEqual(again[i], reduced[i], "Chạy lại tool phải ra đúng ảnh cũ");
            if (reduced[i].a > 0)
                colors.Add(reduced[i].r << 16 | reduced[i].g << 8 | reduced[i].b);
        }

        Assert.LessOrEqual(colors.Count, 8);
        Assert.Greater(colors.Count, 1);
    }

    [Test]
    public void ReducePalette_KeepsColorsWhenThereAreAlreadyFewEnough()
    {
        var a = new Color32(10, 20, 30, 255);
        var b = new Color32(200, 100, 50, 255);
        var cells = new[] { a, b, a, Clear, b, a };

        Color32[] reduced = PixelArtGrid.ReducePalette(cells, 8);

        Assert.AreEqual((Color32)a, reduced[0]);
        Assert.AreEqual((Color32)b, reduced[1]);
        Assert.AreEqual(0, reduced[3].a);
    }

    [Test]
    public void ReducePalette_AllClearDoesNotThrow()
    {
        Color32[] reduced = PixelArtGrid.ReducePalette(new[] { Clear, Clear }, 8);

        Assert.AreEqual(0, reduced[0].a);
    }

    [Test]
    public void GetBodyTopRow_IgnoresFinAndCockpitBump()
    {
        const int columns = 100;
        const int rows = 40;
        var cells = new Color32[columns * rows];
        var metal = new Color32(90, 100, 120, 255);

        for (int x = 0; x < columns; x++)
        {
            int top = x >= 90 ? 35 : 19;
            for (int y = 10; y <= top; y++)
                cells[y * columns + x] = metal;
        }

        Assert.AreEqual(19, PixelArtGrid.GetBodyTopRow(cells, columns, rows));
    }

    [Test]
    public void GetBodyTopRow_EmptyImageReturnsMinusOne()
    {
        Assert.AreEqual(-1, PixelArtGrid.GetBodyTopRow(new Color32[16], 4, 4));
    }

    [Test]
    public void PaintCells_DrawsEachCellAsAnEvenBlock()
    {
        var a = new Color32(10, 20, 30, 255);
        var b = new Color32(40, 50, 60, 255);
        var cells = new[] { a, b, Clear, a };

        Color32[] output = PixelArtGrid.PaintCells(cells, 2, 2, 4, 8, 8, 0, 0);

        Assert.AreEqual(64, output.Length);
        Assert.AreEqual((Color32)a, output[0]);
        Assert.AreEqual((Color32)a, output[3 * 8 + 3], "Góc trên phải của ô (0, 0)");
        Assert.AreEqual((Color32)b, output[4], "Ô (1, 0) bắt đầu đúng ở x = 4");
        Assert.AreEqual(0, output[4 * 8].a, "Ô (0, 1) trong suốt");
        Assert.AreEqual((Color32)a, output[7 * 8 + 7]);
    }

    [Test]
    public void PaintCells_ShiftsCellsAndDropsThoseOutsideTheImage()
    {
        var a = new Color32(10, 20, 30, 255);
        var b = new Color32(40, 50, 60, 255);
        var cells = new[] { a, b };

        Color32[] output = PixelArtGrid.PaintCells(cells, 2, 1, 4, 8, 8, 1, 1);

        Assert.AreEqual((Color32)a, output[4 * 8 + 4]);
        Assert.AreEqual(0, output[0].a);
        Assert.AreEqual(0, output[4 * 8].a);

        Assert.DoesNotThrow(() => PixelArtGrid.PaintCells(cells, 2, 1, 4, 8, 8, -5, -5));
    }

    [Test]
    public void IsEvenGrid_ChecksEveryBlock()
    {
        var a = new Color32(10, 20, 30, 255);
        var b = new Color32(40, 50, 60, 255);
        Color32[] even = PixelArtGrid.PaintCells(new[] { a, b, b, a }, 2, 2, 4, 8, 8, 0, 0);

        Assert.IsTrue(PixelArtGrid.IsEvenGrid(even, 8, 8, 4));

        var broken = (Color32[])even.Clone();
        broken[2 * 8 + 1] = b;

        Assert.IsFalse(PixelArtGrid.IsEvenGrid(broken, 8, 8, 4));
    }
}
