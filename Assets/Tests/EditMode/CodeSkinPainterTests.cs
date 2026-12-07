using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class CodeSkinPainterTests
{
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

    private static Color32[][] DefaultCells(string sheetPath, SkinSheet kind, out int columns, out int rows)
    {
        Color32[] sheet = Load(sheetPath, out int w, out int h);
        SkinFrames frames = SkinArtMath.BuildFrames(sheet, w, h, kind);
        Assert.IsNotNull(frames);
        int cell = PixelWorld.GetTexelsPerCell(frames.pixelsPerUnit, SkinArtMath.VisualScale);
        int c = 0, r = 0;
        Color32[][] result = frames.frames.Select(f => CodeSkinPainter.ToCells(f, frames.width, frames.height, cell, out c, out r)).ToArray();
        columns = c;
        rows = r;
        return result;
    }

    private static float Hue(Color32 c)
    {
        Color.RGBToHSV(c, out float h, out _, out _);
        return h;
    }

    private static bool IsBlue(Color32 c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return c.a > 0 && h > 0.5f && h < 0.72f && s > 0.55f && v > 0.4f;
    }

    [TestCase("chumn_ember", CodeSkin.Ninja)]
    [TestCase("chumn_mint", CodeSkin.Knight)]
    [TestCase("chumn_violet", CodeSkin.Robot)]
    [TestCase("ship_ember", CodeSkin.Military)]
    [TestCase("ship_ocean", CodeSkin.Future)]
    [TestCase("ship_gold", CodeSkin.Royal)]
    [TestCase("chumn_default", CodeSkin.None)]
    public void ForSkinId_MapsThemes(string id, CodeSkin expected)
    {
        Assert.AreEqual(expected, CodeSkinPainter.ForSkinId(id));
    }

    [Test]
    public void Classify_LavenderShadingIsSuit_BrightBlueIsEnergy()
    {
        Assert.AreEqual(CodeSkinPainter.Suit, CodeSkinPainter.Classify(new Color32(150, 140, 190, 255), out _), "Bóng tím nhạt của bộ đồ không phải kính");
        Assert.AreEqual(CodeSkinPainter.Energy, CodeSkinPainter.Classify(new Color32(30, 120, 255, 255), out _));
        Assert.AreEqual(CodeSkinPainter.Accent, CodeSkinPainter.Classify(new Color32(240, 110, 20, 255), out _));
        Assert.AreEqual(CodeSkinPainter.Outline, CodeSkinPainter.Classify(new Color32(10, 10, 14, 255), out _));
        Assert.AreEqual(CodeSkinPainter.Empty, CodeSkinPainter.Classify(new Color32(0, 0, 0, 0), out _));
    }

    [TestCase(CodeSkin.Ninja)]
    [TestCase(CodeSkin.Knight)]
    [TestCase(CodeSkin.Robot)]
    public void PaintChumn_KeepsSilhouette(CodeSkin skin)
    {
        foreach ((string path, SkinSheet kind) in new[] { ("WORKING/skin-reference/idle_reference.png", SkinSheet.Idle), ("Assets/Art/Player/Sprites/run_cycle.png", SkinSheet.Run), ("WORKING/skin-reference/attack_reference.png", SkinSheet.Attack) })
        {
            Color32[][] frames = DefaultCells(path, kind, out int w, out int h);
            foreach (Color32[] cells in frames)
            {
                Color32[] painted = CodeSkinPainter.PaintChumn(cells, w, h, skin);
                for (int i = 0; i < cells.Length; i++)
                {
                    int x = i % w, y = i / w;
                    if (cells[i].a > 0)
                    {
                        Assert.Greater(painted[i].a, 0, skin + " " + kind + ": ô có hình không được mất");
                    }
                    else if (painted[i].a > 0)
                    {
                        bool behind = Enumerable.Range(0, w).Where(px => cells[y * w + px].a > 0).DefaultIfEmpty(-1).Min() > x;
                        Assert.IsTrue(skin == CodeSkin.Ninja && behind, skin + " " + kind + ": chỉ khăn ninja được thêm ô (phía sau), ô (" + x + ", " + y + ")");
                    }
                }

                int top = Enumerable.Range(0, h).Last(y => Enumerable.Range(0, w).Any(x => cells[y * w + x].a > 0));
                Assert.IsFalse(Enumerable.Range(0, w).Any(x => top + 1 < h && painted[(top + 1) * w + x].a > 0), skin + ": không được cao thêm");
            }
        }
    }

    [Test]
    public void PaintChumn_RecolorsEnergy_VisorSeparateFromBlade()
    {
        Color32[][] attack = DefaultCells("WORKING/skin-reference/attack_reference.png", SkinSheet.Attack, out int w, out int h);
        Color32[] ninja = CodeSkinPainter.PaintChumn(attack[3], w, h, CodeSkin.Ninja);

        Assert.IsFalse(ninja.Any(IsBlue), "Không còn ô xanh của hình gốc");
        Assert.Greater(ninja.Count(c => c.a > 0 && (Hue(c) < 0.05f || Hue(c) > 0.95f) && c.r > 180), 30, "Vệt chém ninja màu đỏ");

        int[] kinds = CodeSkinPainter.ClassifyFrame(attack[3], w, h, out _);
        Assert.Greater(kinds.Count(k => k == CodeSkinPainter.Visor), 4, "Có tìm ra kính mũ");
        Assert.Greater(kinds.Count(k => k == CodeSkinPainter.Energy), kinds.Count(k => k == CodeSkinPainter.Visor), "Vệt chém không bị coi là kính mũ");

        int redSlit = Enumerable.Range(0, kinds.Length).Count(i => kinds[i] == CodeSkinPainter.Visor && ninja[i].r > 200 && ninja[i].g < 100);
        Assert.Greater(redSlit, 0, "Kính ninja có khe mắt đỏ sáng");
    }

    private static int Count(Color32[] cells, System.Func<float, float, float, bool> hsv)
    {
        int n = 0;
        foreach (Color32 c in cells)
        {
            if (c.a == 0) continue;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (hsv(h, s, v)) n++;
        }

        return n;
    }

    private static bool Red(float h, float s, float v) => (h < 0.04f || h > 0.95f) && s > 0.5f && v > 0.3f;
    private static bool Orange(float h, float s, float v) => h >= 0.04f && h < 0.16f && s > 0.5f && v > 0.3f;
    private static bool Blue(float h, float s, float v) => h > 0.55f && h < 0.72f && s > 0.45f && v > 0.2f;

    private static Color32[] PaintedIdle(CodeSkin skin, out int w, out int h)
    {
        Color32[] cells = DefaultCells("WORKING/skin-reference/idle_reference.png", SkinSheet.Idle, out w, out h)[0];
        return CodeSkinPainter.PaintChumn(cells, w, h, skin);
    }

    [Test]
    public void Ninja_IsBlackAndRed_NoOrange()
    {
        Color32[] ninja = PaintedIdle(CodeSkin.Ninja, out _, out _);
        Assert.AreEqual(0, Count(ninja, Orange), "Ninja đen đỏ: không còn ô cam");
        Assert.Greater(Count(ninja, Red), 5, "Có điểm nhấn đỏ");
        Assert.Greater(Count(ninja, (hh, s, v) => v < 0.45f), Count(ninja, (hh, s, v) => v >= 0.45f), "Chủ đạo tối (đen)");
    }

    [Test]
    public void Knight_IsSilverAndBlack_NoRed()
    {
        Color32[] knight = PaintedIdle(CodeSkin.Knight, out _, out _);
        Assert.AreEqual(0, Count(knight, Red) + Count(knight, Orange), "Knight bạc đen: không còn đỏ / cam");
        Assert.Greater(Count(knight, (hh, s, v) => s < 0.25f && v > 0.6f), 20, "Có nhiều ô bạc sáng");
    }

    [Test]
    public void Robot_IsRedAndOrange()
    {
        Color32[] robot = PaintedIdle(CodeSkin.Robot, out _, out _);
        Assert.Greater(Count(robot, Red), 20, "Robot có phần đỏ");
        Assert.Greater(Count(robot, Orange), 20, "Robot có phần cam");
        Assert.AreEqual(0, Count(robot, Blue), "Không còn xanh nước biển");
    }

    private static Color32[] PaintedShip(CodeSkin skin, out Color32[] original)
    {
        Color32[] ship = Load("Assets/Art/Ship/SpaceShip.png", out int w, out int h);
        original = CodeSkinPainter.ToCells(ship, w, h, SkinArtMath.ShipCellSize, out int columns, out int rows);
        return CodeSkinPainter.PaintShip(original, columns, rows, skin);
    }

    [Test]
    public void Military_IsGreenCamo()
    {
        Color32[] ship = PaintedShip(CodeSkin.Military, out _);
        int green = Count(ship, (h, s, v) => h > 0.2f && h < 0.45f && s > 0.25f);
        Assert.Greater(green, Count(ship, (h, s, v) => s > 0.25f) * 0.7f, "Rằn ri chủ yếu xanh lá");
    }

    [Test]
    public void Future_IsTurquoiseBlue()
    {
        Color32[] ship = PaintedShip(CodeSkin.Future, out _);
        int blue = Count(ship, (h, s, v) => h > 0.47f && h < 0.62f && s > 0.3f);
        Assert.Greater(blue, Count(ship, (h, s, v) => v >= 0.16f) * 0.6f, "Tàu FUTURE chủ yếu xanh dương ngọc");
    }

    [Test]
    public void Royal_IsGold_NoPurple()
    {
        Color32[] ship = PaintedShip(CodeSkin.Royal, out _);
        Assert.AreEqual(0, Count(ship, (h, s, v) => h > 0.7f && h < 0.92f && s > 0.3f), "Royal vàng gold: không còn tím");
        int gold = Count(ship, (h, s, v) => h > 0.08f && h < 0.17f && s > 0.4f);
        Assert.Greater(gold, Count(ship, (h, s, v) => v >= 0.16f) * 0.7f, "Chủ yếu vàng");
    }

    private static float Luma(Color32 c) => (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

    private static bool IsHull(Color32 c)
    {
        if (c.a == 0) return false;
        Color.RGBToHSV(c, out float h, out float s, out float v);
        bool window = h > 0.5f && h < 0.7f && s > 0.62f && v > 0.45f;
        bool light = (h < 0.12f || h > 0.95f) && s > 0.5f && v > 0.5f;
        return v >= 0.16f && !window && !light;
    }

    [TestCase(CodeSkin.Military)]
    [TestCase(CodeSkin.Future)]
    [TestCase(CodeSkin.Royal)]
    public void PaintShip_FollowsBaseShading(CodeSkin skin)
    {
        Color32[] ship = PaintedShip(skin, out Color32[] original);

        double n = 0, sa = 0, sb = 0, saa = 0, sbb = 0, sab = 0;
        for (int i = 0; i < original.Length; i++)
        {
            if (!IsHull(original[i])) continue;
            double a = Luma(original[i]), b = Luma(ship[i]);
            n++; sa += a; sb += b; saa += a * a; sbb += b * b; sab += a * b;
        }

        double cov = sab / n - sa / n * (sb / n);
        double corr = cov / System.Math.Sqrt((saa / n - sa / n * (sa / n)) * (sbb / n - sb / n * (sb / n)));
        Assert.Greater(corr, 0.85, skin + ": sáng tối của skin phải theo đổ bóng tàu gốc (mịn như tàu mặc định)");
    }

    [TestCase(CodeSkin.Military)]
    [TestCase(CodeSkin.Future)]
    [TestCase(CodeSkin.Royal)]
    public void PaintShip_NoExtraHardSteps(CodeSkin skin)
    {
        Color32[] ship = PaintedShip(skin, out Color32[] original);
        Color32[] raw = Load("Assets/Art/Ship/SpaceShip.png", out int w, out int h);
        CodeSkinPainter.ToCells(raw, w, h, SkinArtMath.ShipCellSize, out int columns, out _);

        int baseSteps = 0, skinSteps = 0;
        for (int i = 0; i < original.Length; i++)
        {
            int right = i + 1;
            if (i % columns == columns - 1 || !IsHull(original[i]) || !IsHull(original[right])) continue;
            if (Mathf.Abs(Luma(original[i]) - Luma(original[right])) > 0.12f) baseSteps++;
            if (Mathf.Abs(Luma(ship[i]) - Luma(ship[right])) > 0.12f) skinSteps++;
        }

        Assert.LessOrEqual(skinSteps, baseSteps * 1.25f + 40, skin + ": không thêm nhiều bậc sáng tối gắt (đỡ vỡ ô) — tàu gốc " + baseSteps + ", skin " + skinSteps);
    }

    [TestCase(CodeSkin.Military)]
    [TestCase(CodeSkin.Future)]
    [TestCase(CodeSkin.Royal)]
    public void PaintShip_KeepsExactShape_ChangesPaint(CodeSkin skin)
    {
        Color32[] ship = Load("Assets/Art/Ship/SpaceShip.png", out int w, out int h);
        Color32[] cells = CodeSkinPainter.ToCells(ship, w, h, SkinArtMath.ShipCellSize, out int columns, out int rows);
        Color32[] painted = CodeSkinPainter.PaintShip(cells, columns, rows, skin);

        int changed = 0, opaque = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            Assert.AreEqual(cells[i].a > 0, painted[i].a > 0, skin + ": dáng tàu phải trùng tuyệt đối (ô " + i + ")");
            if (cells[i].a == 0) continue;
            opaque++;
            if (!cells[i].Equals(painted[i])) changed++;
        }

        Assert.Greater(changed, opaque / 2, skin + ": phần lớn thân tàu phải đổi màu");

        Color32[] back = CodeSkinPainter.FromCells(painted, columns, rows, SkinArtMath.ShipCellSize, w, h);
        Assert.AreEqual(w * h, back.Length);
    }

    [Test]
    public void ToCells_FromCells_RoundTrip()
    {
        const int w = 8, h = 4, cell = 2;
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = new Color32((byte)(x / cell * 40), (byte)(y / cell * 80), 0, 255);

        Color32[] cells = CodeSkinPainter.ToCells(pixels, w, h, cell, out int c, out int r);
        Assert.AreEqual(4, c);
        Assert.AreEqual(2, r);
        CollectionAssert.AreEqual(pixels, CodeSkinPainter.FromCells(cells, c, r, cell, w, h));
    }
}
