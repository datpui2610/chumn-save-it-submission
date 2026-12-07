using NUnit.Framework;
using UnityEngine;

public class PixelFxTests
{
    [Test]
    public void CreateSprite_IsPointAndOneCellPerTexel()
    {
        Sprite sprite = PixelFx.CreateSprite(new Color32[4 * 3], 4, 3, "Test");

        Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
        Assert.AreEqual(1f / PixelWorld.CellSize, sprite.pixelsPerUnit, 0.01f);
        Assert.AreEqual(4 * PixelWorld.CellSize, sprite.bounds.size.x, 0.001f, "Cạnh sprite = số texel × cỡ ô");
        Assert.AreEqual(3 * PixelWorld.CellSize, sprite.bounds.size.y, 0.001f);
    }

    [Test]
    public void Square_IsCachedPerColor()
    {
        Assert.AreSame(PixelFx.Square(Color.red), PixelFx.Square(Color.red));
        Assert.AreNotSame(PixelFx.Square(Color.red), PixelFx.Square(Color.blue));
        Assert.AreEqual(FilterMode.Point, PixelFx.Square(Color.red).texture.filterMode);
    }

    [Test]
    public void Disc_RasterizedOnCells()
    {
        var fill = new Color32(255, 255, 255, 255);
        var rim = new Color32(200, 0, 0, 255);
        Color32[] texels = PixelFx.RasterizeDisc(3, fill, rim);

        Assert.AreEqual(7 * 7, texels.Length, "Bán kính 3 → 7 × 7 ô");
        Assert.AreEqual(fill, texels[3 * 7 + 3], "Tâm đục");
        Assert.AreEqual(0, texels[0].a, "Góc trong suốt");
        Assert.AreEqual(rim, texels[3 * 7 + 0], "Mép trái (viền 1 ô) màu viền");
        Assert.AreEqual(7, PixelFx.Disc(3).texture.width);
    }

    [Test]
    public void Crescent_HasThickSideAndClearCenterOfInnerCircle()
    {
        Color32[] texels = PixelFx.RasterizeCrescent(21, 0f, 4);

        Assert.Greater(texels[10 * 21 + 0].a, 0, "Phần dày (phía trái khi góc 0) có ô đục");
        Assert.AreEqual(0, texels[10 * 21 + 14].a, "Trong vòng tròn nhỏ (lệch phải) trong suốt");

        foreach (Color32 c in texels)
            Assert.IsTrue(c.a == 0 || c.a == 64 || c.a == 128 || c.a == 191 || c.a == 255, "Độ đậm theo bậc 1/4");
    }

    [Test]
    public void Crescent_RotatesOnGrid()
    {
        Color32[] right = PixelFx.RasterizeCrescent(21, 0f, 4);
        Color32[] up = PixelFx.RasterizeCrescent(21, 90f, 4);

        Assert.Greater(right[10 * 21 + 0].a, 0, "Góc 0: phần dày ở trái");
        Assert.Greater(up[0 * 21 + 10].a, 0, "Góc 90: phần dày ở dưới");
    }

    [TestCase(3.5f, 3, 4)]
    [TestCase(0.7f, 3, 2)]
    [TestCase(0.3f, 3, 1)]
    [TestCase(0.2f, 2, 1)]
    public void EmberTrail_SmallCellsSpreadAcrossWidth(float widthWorld, int emberCells, int perDrop)
    {
        Assert.AreEqual(emberCells, PixelEmberTrail.GetEmberCells(widthWorld));
        Assert.AreEqual(perDrop, PixelEmberTrail.GetEmbersPerDrop(widthWorld));
        Assert.LessOrEqual(PixelEmberTrail.GetEmberCells(widthWorld), PixelEmberTrail.MaxEmberCells);
    }
}
