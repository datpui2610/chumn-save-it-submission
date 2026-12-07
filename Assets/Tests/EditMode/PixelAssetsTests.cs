using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class PixelAssetsTests
{
    private const string SetupHint = " — chạy Tools > Chumn Pixel > Pixelate Game Sprites (mở scene Game)";
    private const string OriginalsFolder = "WORKING/pixel-originals";
    private const string ManifestPath = OriginalsFolder + "/manifest.txt";

    private static readonly string[] ImportTargets =
    {
        "Assets/Art/Ship/SpaceShip.png",
        "Assets/Art/Meteors/MeteorAssets.png",
        "Assets/Art/VFX/Impact.png",
        "Assets/Art/VFX/ImpactMeteor.png",
        "Assets/Art/Backgrounds/Background 1.png",
        "Assets/Art/Player/Sprites/Player_Idle.png",
        "Assets/Art/Player/Sprites/Run/run_0.png",
        "Assets/Art/VFX/VFX_Bullet.png",
        "Assets/Art/Items/drone_world.png",
        "Assets/Art/Items/missile_world.png",
    };

    private static string[][] Manifest()
    {
        Assert.IsTrue(File.Exists(ManifestPath), "Chưa có " + ManifestPath + SetupHint);
        return File.ReadAllLines(ManifestPath).Where(l => l.Length > 0).Select(l => l.Split('|')).ToArray();
    }

    [Test]
    public void ImportTargets_ArePoint_Uncompressed_NoMip()
    {
        foreach (string path in ImportTargets)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(importer, "Thiếu " + path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);

            Assert.AreEqual(FilterMode.Point, importer.filterMode, path + ": phải Point (không làm mịn)" + SetupHint);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path + ": không nén" + SetupHint);
            Assert.IsFalse(importer.mipmapEnabled, path + ": tắt mipmap" + SetupHint);
            Assert.GreaterOrEqual(importer.maxTextureSize, Mathf.Max(width, height), path + ": Max Size nhỏ hơn ảnh → bị thu nhỏ, nhòe ô" + SetupHint);
        }
    }

    [Test]
    public void Originals_Saved()
    {
        foreach (string path in Manifest().Select(row => row[0]).Distinct())
            Assert.IsTrue(File.Exists(Path.Combine(OriginalsFolder, Path.GetFileName(path))), "Thiếu bản gốc của " + path + SetupHint);
    }

    [Test]
    public void PixelatedSprites_HaveEvenGrid()
    {
        foreach (IGrouping<string, string[]> group in Manifest().GroupBy(row => row[0]))
        {
            var texture = new Texture2D(2, 2);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(group.Key)), "Không đọc được " + group.Key);
            Color32[] pixels = texture.GetPixels32();

            foreach (string[] row in group)
            {
                var rect = new RectInt(int.Parse(row[2]), int.Parse(row[3]), int.Parse(row[4]), int.Parse(row[5]));
                int cellWidth = int.Parse(row[6]), cellHeight = int.Parse(row[7]);

                Assert.IsTrue(PixelArtGrid.IsEvenGridRect(pixels, texture.width, rect, cellWidth, cellHeight),
                    group.Key + " / " + row[1] + ": ô chưa đều " + cellWidth + " × " + cellHeight + SetupHint);
            }

            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void Manifest_CoversMeteorsAndChumn()
    {
        string[] textures = Manifest().Select(row => row[0]).Distinct().ToArray();

        Assert.Contains("Assets/Art/Meteors/MeteorAssets.png", textures, "Thiên thạch chưa pixel hóa" + SetupHint);
        Assert.IsTrue(textures.Any(t => t.StartsWith("Assets/Art/Player/")), "Chumn chưa pixel hóa" + SetupHint);
        CollectionAssert.DoesNotContain(textures, "Assets/Art/Ship/SpaceShip.png", "Tàu đã ô đều, không vẽ lại");
    }
    [Test]
    public void ParticleMaterials_UsePixelSquare()
    {
        var square = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/VFX_PixelSquare.png");
        Assert.IsNotNull(square, "Thiếu VFX_PixelSquare.png" + SetupHint);
        Assert.AreEqual(FilterMode.Point, square.filterMode);

        GameObject fire = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/FireTrail.prefab");
        foreach (ParticleSystemRenderer renderer in fire.GetComponentsInChildren<ParticleSystemRenderer>(true))
            Assert.AreSame(square, renderer.sharedMaterial.mainTexture, "Hạt lửa / khói thiên thạch phải là ô vuông" + SetupHint);

        Material plane = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/M_VFX_Additive.mat");
        Assert.AreSame(square, plane.mainTexture, "Hạt lửa động cơ / gió phải là ô vuông — chạy Tools > Chumn VFX > Setup Plane VFX");
    }

    [Test]
    public void FireTrailParticles_AreSquareCells()
    {
        GameObject fire = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/FireTrail.prefab");
        foreach (ParticleSystem particles in fire.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = particles.main;
            Assert.AreEqual(ParticleSystemScalingMode.Shape, main.scalingMode,
                particles.name + ": hạt to theo scale object → thành chữ nhật lớn" + SetupHint);
            Assert.AreEqual(ParticleSystemCurveMode.Constant, main.startSize.mode, particles.name + ": cỡ hạt cố định" + SetupHint);
            Assert.AreEqual(4f * PixelWorld.CellSize, main.startSize.constant, 0.001f, particles.name + ": cỡ hạt = 4 ô chuẩn" + SetupHint);
        }
    }
    [TestCase("Assets/Art/Items/drone_world.png", "Assets/Art/UI/ShopIcons/icon_drone.png", 1.8f)]
    [TestCase("Assets/Art/Items/missile_world.png", "Assets/Art/UI/ShopIcons/icon_missile.png", 2.2f)]
    public void AutoWeapons_PixelCopies_ShopIconsSmooth(string worldPath, string iconPath, float worldWidth)
    {
        var world = AssetImporter.GetAtPath(worldPath) as TextureImporter;
        Assert.IsNotNull(world, "Thiếu " + worldPath + " — chạy Tools > Chumn Shop > Setup Shop Tabs");
        Assert.AreEqual(FilterMode.Point, world.filterMode, worldPath + ": bản sao màn chơi là pixel");
        Assert.AreEqual(1f / PixelWorld.CellSize, world.spritePixelsPerUnit, 0.01f, worldPath + ": 1 texel = 1 ô chuẩn");
        world.GetSourceTextureWidthAndHeight(out int width, out _);
        Assert.AreEqual(Mathf.RoundToInt(worldWidth / PixelWorld.CellSize), width, worldPath + ": bề ngang = số ô của hình trong màn chơi");

        var icon = AssetImporter.GetAtPath(iconPath) as TextureImporter;
        Assert.IsNotNull(icon, "Thiếu " + iconPath);
        Assert.AreNotEqual(FilterMode.Point, icon.filterMode, iconPath + ": icon Shop phải mượt như các icon khác — chạy Setup Shop Tabs rồi Pixelate Game Sprites");
        Assert.IsFalse(ChumnPixelTargets.Contains(iconPath), iconPath + ": tool pixel không được đụng icon Shop");
    }

    private static class ChumnPixelTargets
    {
        public static bool Contains(string path)
        {
            return File.Exists(ManifestPath) && File.ReadAllLines(ManifestPath).Any(l => l.StartsWith(path + "|"));
        }
    }
}
