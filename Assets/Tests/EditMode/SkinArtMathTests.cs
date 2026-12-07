using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkinArtMathTests
{
    private const string RunSheet = "Assets/Art/Player/Sprites/run_cycle.png";
    private const string AttackSheet = "WORKING/skin-reference/attack_reference.png";
    private const string IdleSheet = "WORKING/skin-reference/idle_reference.png";
    private const string ShipSource = "Assets/Art/Ship/SpaceShip_pixel.png";
    private const string ShipGame = "Assets/Art/Ship/SpaceShip.png";

    private static Color32[] Load(string path, out int width, out int height)
    {
        Assert.IsTrue(File.Exists(path), "Thiếu ảnh " + path);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), path);
        width = texture.width;
        height = texture.height;
        Color32[] pixels = texture.GetPixels32();
        Object.DestroyImmediate(texture);
        return pixels;
    }

    private static (int bottom, int top) InkRows(Color32[] frame, int width, int height)
    {
        int bottom = -1, top = -1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (frame[y * width + x].a == 0)
                    continue;
                if (bottom < 0) bottom = y;
                top = y;
                break;
            }
        }

        return (bottom, top);
    }

    private static float WorldHeight(SkinFrames result, Color32[] frame)
    {
        (int bottom, int top) = InkRows(frame, result.width, result.height);
        return (top - bottom + 1) / result.pixelsPerUnit * SkinArtMath.VisualScale;
    }

    private static void AssertFeet(SkinFrames result, string label)
    {
        float feet = result.pivot.y * result.height / result.pixelsPerUnit * SkinArtMath.VisualScale;
        Assert.AreEqual(SkinArtMath.FeetBelowPivot, feet, 0.03f, label + ": chân phải 1.0 unit dưới pivot như hình đứng yên");

        for (int i = 0; i < result.frames.Length; i++)
            Assert.AreEqual(0, InkRows(result.frames[i], result.width, result.height).bottom, label + " khung " + i + ": chân sát đáy khung");
    }

    [Test]
    public void BuildFrames_Run_FromRunCycle_MatchesIdle()
    {
        Color32[] sheet = Load(RunSheet, out int w, out int h);
        SkinFrames result = SkinArtMath.BuildFrames(sheet, w, h, SkinSheet.Run);

        Assert.IsNotNull(result, "Bộ chạy 6 hình phải cắt được");
        Assert.AreEqual(4, result.frames.Length);
        Assert.IsTrue(result.frames.All(f => f.Length == result.width * result.height), "Mọi khung cùng khổ");
        Assert.AreEqual(result.width / 2f, result.pivot.x * result.width, 0.5f, "Pivot giữa khung theo x");

        float tallest = result.frames.Max(f => WorldHeight(result, f));
        Assert.AreEqual(SkinArtMath.WorldHeight, tallest, PixelWorld.CellSize, "Cao bằng hình đứng yên (2.0 unit)");
        AssertFeet(result, "Chạy");
    }

    [Test]
    public void BuildFrames_Idle_FromReference()
    {
        Color32[] sheet = Load(IdleSheet, out int w, out int h);
        SkinFrames result = SkinArtMath.BuildFrames(sheet, w, h, SkinSheet.Idle);

        Assert.IsNotNull(result);
        Assert.AreEqual(4, result.frames.Length);
        Assert.AreEqual(SkinArtMath.WorldHeight, result.frames.Max(f => WorldHeight(result, f)), PixelWorld.CellSize);
        AssertFeet(result, "Đứng yên");
    }

    [Test]
    public void BuildFrames_Attack_UsesFirstFrameScale()
    {
        Color32[] sheet = Load(AttackSheet, out int w, out int h);
        SkinFrames result = SkinArtMath.BuildFrames(sheet, w, h, SkinSheet.Attack);

        Assert.IsNotNull(result, "Tấm chém có đường kẻ khung vẫn phải cắt được 4 hình");
        Assert.AreEqual(4, result.frames.Length);
        float ready = WorldHeight(result, result.frames[0]);
        Assert.AreEqual(SkinArtMath.AttackReadyHeight, ready, PixelWorld.CellSize, "Khung thủ thế cao như bộ chém gốc");
        Assert.Greater(result.frames.Skip(1).Max(f => WorldHeight(result, f)), ready + PixelWorld.CellSize, "Khung vung kiếm giữ vệt chém");
        AssertFeet(result, "Chém");
    }

    [Test]
    public void BuildFrames_EmptyCell_ReturnsNull()
    {
        const int w = 400, h = 100;
        var sheet = new Color32[w * h];
        foreach (int left in new[] { 20, 120, 220 })
        {
            for (int y = 10; y < 80; y++)
                for (int x = left; x < left + 40; x++)
                    sheet[y * w + x] = new Color32(200, 200, 200, 255);
        }

        Assert.IsNull(SkinArtMath.BuildFrames(sheet, w, h, SkinSheet.Idle), "Thiếu hình → không dựng khung");
    }

    [Test]
    public void RemoveThinLines_ErasesFrameLines_KeepsCharacter()
    {
        const int w = 60, h = 60;
        var pixels = new Color32[w * h];
        var solid = new Color32(255, 255, 255, 255);
        for (int y = 0; y < h; y++) pixels[y * w + 5] = solid;
        for (int x = 0; x < w; x++) pixels[55 * w + x] = solid;
        for (int y = 20; y < 40; y++)
            for (int x = 25; x < 45; x++)
                pixels[y * w + x] = solid;

        SkinArtMath.RemoveThinLines(pixels, w, h, 15, SkinArtMath.LineGap);

        Assert.AreEqual(0, pixels[30 * w + 5].a, "Đường kẻ dọc bị xóa");
        Assert.AreEqual(0, pixels[55 * w + 10].a, "Đường kẻ ngang bị xóa");
        Assert.AreEqual(255, pixels[30 * w + 35].a, "Nhân vật giữ nguyên");
        Assert.AreEqual(255, pixels[20 * w + 25].a, "Mép nhân vật giữ nguyên");
    }

    private static Color32[] DefaultShipSprite()
    {
        Color32[] full = Load(ShipGame, out int w, out _);
        Assert.AreEqual(SkinArtMath.ShipWidth, w);
        var sprite = new Color32[SkinArtMath.ShipWidth * SkinArtMath.ShipSpriteHeight];
        System.Array.Copy(full, 0, sprite, 0, sprite.Length);
        return sprite;
    }

    [Test]
    public void BuildShip_FromShipPixel_OverlapsDefault()
    {
        Color32[] raw = Load(ShipSource, out int w, out int h);
        Color32[] ship = SkinArtMath.BuildShip(raw, w, h, DefaultShipSprite(), out float overlap);

        Assert.IsNotNull(ship);
        Assert.AreEqual(SkinArtMath.ShipWidth * SkinArtMath.ShipSpriteHeight, ship.Length, "Cùng khổ sprite tàu gốc");
        Assert.GreaterOrEqual(overlap, SkinArtMath.MinShipOverlap, "Cùng ảnh nguồn → phải trùng dáng tàu gốc");
    }

    [Test]
    public void BuildShip_ShiftedShip_FailsOverlap()
    {
        Color32[] raw = Load(ShipSource, out int w, out int h);
        var moved = new Color32[raw.Length];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int sx = Mathf.FloorToInt((x - 120) / 0.9f);
                int sy = Mathf.FloorToInt(y / 0.9f);
                if (sx >= 0 && sx < w && sy >= 0 && sy < h)
                    moved[y * w + x] = raw[sy * w + sx];
            }
        }

        SkinArtMath.BuildShip(moved, w, h, DefaultShipSprite(), out float overlap);
        Assert.Less(overlap, SkinArtMath.MinShipOverlap, "Tàu đổi cỡ → không được coi là cùng dáng");
    }

    [Test]
    public void SilhouetteOverlap_IdenticalIsOne_DisjointIsZero()
    {
        var a = new Color32[8];
        var b = new Color32[8];
        a[1] = a[2] = new Color32(0, 0, 0, 255);
        b[5] = b[6] = new Color32(0, 0, 0, 255);

        Assert.AreEqual(1f, SkinArtMath.SilhouetteOverlap(a, a, 128), 1e-5f);
        Assert.AreEqual(0f, SkinArtMath.SilhouetteOverlap(a, b, 128), 1e-5f);
    }
}
