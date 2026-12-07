using System.IO;
using NUnit.Framework;
using UnityEngine;

public class ShipArtTests
{
    private const string ShipPath = "Assets/Art/Ship/SpaceShip.png";
    private const int Width = 2172;
    private const int Height = 724;
    private const int CellSize = 4;

    private static Color32[] ReadShip()
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(ShipPath)));
            Assert.AreEqual(Width, texture.width, "Khổ ảnh phải giữ nguyên để các sprite đã cắt vẫn đúng chỗ");
            Assert.AreEqual(Height, texture.height);
            return texture.GetPixels32();
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void Ship_EveryArtPixelIsAnEvenSquare()
    {
        Assert.IsTrue(PixelArtGrid.IsEvenGrid(ReadShip(), Width, Height, CellSize), "Mỗi ô phải đúng 4 x 4 px một màu");
    }

    [Test]
    public void Ship_HasNoSoftEdges()
    {
        foreach (Color32 pixel in ReadShip())
            Assert.IsTrue(pixel.a == 0 || pixel.a == 255, "Ô chỉ đặc hoặc trong suốt hẳn");
    }

    [Test]
    public void Ship_FuselageTopIsWhereChumnStands()
    {
        Color32[] pixels = ReadShip();
        int columns = Width / CellSize;
        int rows = Height / CellSize;
        var cells = new Color32[columns * rows];

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
                cells[row * columns + column] = pixels[row * CellSize * Width + column * CellSize];
        }

        Assert.AreEqual(99, PixelArtGrid.GetBodyTopRow(cells, columns, rows), "Mặt trên thân tàu cách đáy ảnh 400 px");
    }

    [Test]
    public void Ship_FitsInsideTheSprite()
    {
        Color32[] pixels = ReadShip();

        for (int y = 687; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
                Assert.AreEqual(0, pixels[y * Width + x].a, "Phần trên hàng 687 không hiện trong game");
        }
    }
}
