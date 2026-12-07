using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class GunVisualTests
{
    private static Color32 Cell(Color32[] pixels, int x, int rowFromTop)
    {
        return pixels[(GunArt.Height - 1 - rowFromTop) * GunArt.Width + x];
    }

    private static void AssertNear(Vector2 expected, Vector2 actual, float tolerance, string message = "")
    {
        Assert.Less(Vector2.Distance(expected, actual), tolerance, message + " expected " + expected + " got " + actual);
    }

    [Test]
    public void Paint_SizeAndTransparentCorners()
    {
        Color32[] pixels = GunArt.Paint();
        Assert.AreEqual(GunArt.Width * GunArt.Height, pixels.Length);
        Assert.AreEqual(60, pixels.Length);

        Assert.AreEqual(0, Cell(pixels, 0, 0).a, "Góc trên trái trong suốt");
        Assert.AreEqual(0, Cell(pixels, 9, 0).a, "Góc trên phải trong suốt");
        Assert.AreEqual(0, Cell(pixels, 0, 5).a, "Góc dưới trái trong suốt");
        Assert.AreEqual(0, Cell(pixels, 9, 5).a, "Góc dưới phải trong suốt");

        Assert.AreEqual(255, Cell(pixels, GunArt.GripCell.x, GunArt.GripCell.y).a, "Ô cầm có màu");
        Assert.AreEqual(255, Cell(pixels, GunArt.MuzzleCell.x, GunArt.MuzzleCell.y).a, "Ô đầu nòng có màu");

        Color32 tip = Cell(pixels, 8, 1);
        Assert.Greater(tip.b, tip.r, "Đầu nòng xanh như kính mũ");
    }

    [Test]
    public void Paint_UsesFewColors()
    {
        int colors = GunArt.Paint().Where(c => c.a > 0).Distinct().Count();
        Assert.LessOrEqual(colors, 4, "Ít màu như pixel art màn chơi");
    }

    [Test]
    public void IsVisible_OnlyWithGunAndNotAttacking()
    {
        Assert.IsTrue(GunVisual.IsVisible(true, false));
        Assert.IsFalse(GunVisual.IsVisible(false, false), "Chưa mua súng");
        Assert.IsFalse(GunVisual.IsVisible(true, true), "Đang chém → cất súng");
    }

    [Test]
    public void ShouldAim_FalseWhenPausedAttackingOrOverUi()
    {
        Assert.IsTrue(GunVisual.ShouldAim(true, 1f, true, false, true, false));
        Assert.IsFalse(GunVisual.ShouldAim(true, 0f, true, false, true, false), "Shop / Pause");
        Assert.IsFalse(GunVisual.ShouldAim(true, 1f, true, false, true, true), "Đang chém");
        Assert.IsFalse(GunVisual.ShouldAim(true, 1f, true, true, true, false), "Chuột trên nút UI");
        Assert.IsFalse(GunVisual.ShouldAim(true, 1f, true, false, false, false), "Không giữ chuột phải");
        Assert.IsFalse(GunVisual.ShouldAim(true, 1f, false, false, true, false), "Chưa mua súng");
        Assert.IsFalse(GunVisual.ShouldAim(false, 1f, true, false, true, false), "Game Over");
    }

    [Test]
    public void GetFacingLeft_FollowsTargetOnlyWhileAiming()
    {
        Assert.IsTrue(GunVisual.GetFacingLeft(true, -3f, 0f, false), "Chuột bên trái → nhìn trái");
        Assert.IsFalse(GunVisual.GetFacingLeft(true, 3f, 0f, true), "Chuột bên phải → nhìn phải");
        Assert.IsTrue(GunVisual.GetFacingLeft(false, 3f, 0f, true), "Không ngắm → giữ hướng cũ");
        Assert.IsFalse(GunVisual.GetFacingLeft(false, -3f, 0f, false), "Không ngắm → giữ hướng cũ");
    }

    [Test]
    public void GetAimDirection_PointsAtTarget()
    {
        AssertNear(new Vector2(0.6f, 0.8f), GunVisual.GetAimDirection(Vector2.zero, new Vector2(3f, 4f), false), 0.001f);
        AssertNear(new Vector2(-0.6f, 0.8f), GunVisual.GetAimDirection(Vector2.zero, new Vector2(-3f, 4f), true), 0.001f);
    }

    [Test]
    public void GetAimDirection_TargetBehindGrip_NeverPointsBackward()
    {
        Vector2 dir = GunVisual.GetAimDirection(Vector2.zero, new Vector2(-0.2f, 2f), false);
        Assert.GreaterOrEqual(dir.x, 0f);
        AssertNear(Vector2.up, dir, 0.001f);

        Vector2 left = GunVisual.GetAimDirection(Vector2.zero, new Vector2(0.2f, -2f), true);
        Assert.LessOrEqual(left.x, 0f);
        AssertNear(Vector2.down, left, 0.001f);

        AssertNear(Vector2.right, GunVisual.GetAimDirection(Vector2.one, Vector2.one, false), 0.001f, "Trùng tay cầm, nhìn phải");
        AssertNear(Vector2.left, GunVisual.GetAimDirection(Vector2.one, Vector2.one, true), 0.001f, "Trùng tay cầm, nhìn trái");
    }

    [Test]
    public void GetMuzzlePosition_RightAndLeftMirror()
    {
        Vector2 grip = new Vector2(1f, 2f);
        float cell = PixelWorld.CellSize;

        AssertNear(grip + new Vector2(7.5f, 2f) * cell, GunVisual.GetMuzzlePosition(grip, Vector2.right, false), 0.001f, "Nhìn phải");
        AssertNear(grip + new Vector2(-7.5f, 2f) * cell, GunVisual.GetMuzzlePosition(grip, Vector2.left, true), 0.001f, "Nhìn trái");
        AssertNear(grip + new Vector2(-2f, 7.5f) * cell, GunVisual.GetMuzzlePosition(grip, Vector2.up, false), 0.001f, "Chĩa lên");
    }

    [Test]
    public void GetRecoilCells_OneStepThenZero()
    {
        Assert.AreEqual(1f, GunVisual.GetRecoilCells(0f));
        Assert.AreEqual(1f, GunVisual.GetRecoilCells(0.05f));
        Assert.AreEqual(0f, GunVisual.GetRecoilCells(1f / 12f), "Hết 1 bước hình (12 hình / giây)");
        Assert.AreEqual(0f, GunVisual.GetRecoilCells(-0.1f), "Chưa bắn");
    }

    [Test]
    public void GunWorldSprite_PointPixelSized()
    {
        const string path = "Assets/Art/Items/gun_world.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        Assert.IsNotNull(importer, "Chưa có " + path + " — chạy Tools > Chumn Gun > Setup Gun Visual");
        Assert.AreEqual(FilterMode.Point, importer.filterMode);
        Assert.IsFalse(importer.mipmapEnabled);
        Assert.AreEqual(1f / PixelWorld.CellSize, importer.spritePixelsPerUnit, 0.01f, "1 texel = 1 ô chuẩn");

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Assert.IsNotNull(sprite);
        Assert.AreEqual(GunArt.Width, (int)sprite.rect.width);
        Assert.AreEqual(GunArt.Height, (int)sprite.rect.height);
        AssertNear(GunArt.PivotNormalized, sprite.pivot / sprite.rect.size, 0.001f, "Pivot ở chỗ tay cầm");
    }

    [Test]
    public void GetGripLocal_MirrorsX()
    {
        AssertNear(new Vector2(0.281f, -0.156f), GunVisual.GetGripLocal(false), 0.001f);
        AssertNear(new Vector2(-0.281f, -0.156f), GunVisual.GetGripLocal(true), 0.001f);
    }
}
