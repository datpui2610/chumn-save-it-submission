using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SkinArtAssetsTests
{
    private const string SetupHint = " — chạy Tools > Chumn Skin > Setup Skin Art";
    private const string TempFolder = "Temp/SkinArtTest";
    private const string IdleTexture = "Assets/Art/Player/Sprites/Player_Idle.png";

    private static readonly string[] DefaultClips =
    {
        "Assets/Art/Player/Sprites/Player_Idle.anim",
        "Assets/Art/Player/Sprites/Player_Run.anim",
        "Assets/Art/Player/Sprites/Player_JumpRise.anim",
        "Assets/Art/Player/Sprites/Player_JumpFall.anim",
        "Assets/Art/Player/Sprites/Player_Attack.anim",
    };

    private static SkinData[] LoadAll()
    {
        return AssetDatabase.FindAssets("t:SkinData", new[] { "Assets/Data/Skins" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<SkinData>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();
    }

    private static IEnumerable<SkinSettings> SkinsWithArt(SkinTarget target)
    {
        return LoadAll().Select(s => s.Settings)
            .Where(s => !s.isDefault && s.target == target && SkinArtMath.HasArt(SkinArtMath.SkinFolder(s.skinId), target));
    }

    private static Sprite[] Keys(AnimationClip clip)
    {
        EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b => b.propertyName == "m_Sprite");
        return AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(k => (Sprite)k.value).ToArray();
    }

    private static Color32[] ReadPixels(string path, out int width, out int height)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), path);
        width = texture.width;
        height = texture.height;
        Color32[] pixels = texture.GetPixels32();
        Object.DestroyImmediate(texture);
        return pixels;
    }

    private static float InkHeight(Sprite sprite)
    {
        Color32[] pixels = ReadPixels(AssetDatabase.GetAssetPath(sprite), out int width, out int height);
        int bottom = -1, top = -1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * width + x].a == 0) continue;
                if (bottom < 0) bottom = y;
                top = y;
                break;
            }
        }

        return (top - bottom + 1) / sprite.pixelsPerUnit * SkinArtMath.VisualScale;
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(TempFolder))
            Directory.Delete(TempFolder, true);
    }

    [Test]
    public void HasCompleteArt_NeedsAllThreeSheets()
    {
        Directory.CreateDirectory(TempFolder);
        File.WriteAllBytes(Path.Combine(TempFolder, SkinArtMath.GetSheetFile(SkinSheet.Idle)), new byte[1]);
        File.WriteAllBytes(Path.Combine(TempFolder, SkinArtMath.GetSheetFile(SkinSheet.Run)), new byte[1]);
        Assert.IsFalse(SkinArtMath.HasCompleteArt(TempFolder, SkinTarget.Chumn), "Thiếu tấm chém → chưa đủ");

        File.WriteAllBytes(Path.Combine(TempFolder, SkinArtMath.GetSheetFile(SkinSheet.Attack)), new byte[1]);
        Assert.IsTrue(SkinArtMath.HasCompleteArt(TempFolder, SkinTarget.Chumn));
        Assert.IsFalse(SkinArtMath.HasCompleteArt(TempFolder, SkinTarget.Ship), "Tàu cần ship.png");

        File.WriteAllBytes(Path.Combine(TempFolder, SkinArtMath.ShipFile), new byte[1]);
        Assert.IsTrue(SkinArtMath.HasCompleteArt(TempFolder, SkinTarget.Ship));
        Assert.IsFalse(SkinArtMath.HasCompleteArt("Temp/NoSuchSkinFolder", SkinTarget.Ship));
    }

    [Test]
    public void HasArt_CountsCodeSkinMarker()
    {
        Directory.CreateDirectory(TempFolder);
        Assert.IsFalse(SkinArtMath.HasArt(TempFolder, SkinTarget.Chumn));

        File.WriteAllText(Path.Combine(TempFolder, CodeSkinPainter.MarkerFile), "test");
        Assert.IsTrue(SkinArtMath.IsCodeSkin(TempFolder));
        Assert.IsTrue(SkinArtMath.HasArt(TempFolder, SkinTarget.Chumn));
        Assert.IsTrue(SkinArtMath.HasArt(TempFolder, SkinTarget.Ship));
        Assert.IsFalse(SkinArtMath.HasCompleteArt(TempFolder, SkinTarget.Chumn), "Đánh dấu vẽ bằng code không phải ảnh ChatGPT");
    }

    [Test]
    public void SkinNames_SyncedToThemes()
    {
        Dictionary<string, string> names = SkinSettings.CreateDefaults().ToDictionary(s => s.skinId, s => s.displayName);
        foreach (SkinData skin in LoadAll())
            Assert.AreEqual(names[skin.Settings.skinId], skin.Settings.displayName, skin.Settings.skinId + ": tên theo chủ đề" + SetupHint);
    }

    [Test]
    public void ArtlessSkins_HaveNoArtAssigned()
    {
        foreach (SkinSettings skin in LoadAll().Select(s => s.Settings).Where(s => !s.isDefault))
        {
            if (SkinArtMath.HasArt(SkinArtMath.SkinFolder(skin.skinId), skin.target))
                continue;

            Assert.IsNull(skin.chumnController, skin.skinId + ": chưa đủ ảnh mà có controller" + SetupHint);
            Assert.IsNull(skin.shipSprite, skin.skinId + ": chưa đủ ảnh mà có sprite tàu" + SetupHint);
        }
    }

    [Test]
    public void ArtSkins_FramesMatchIdle()
    {
        Sprite idle = AssetDatabase.LoadAllAssetsAtPath(IdleTexture).OfType<Sprite>().OrderBy(s => s.name).First();
        float idleHeight = InkHeight(idle);

        foreach (SkinSettings skin in SkinsWithArt(SkinTarget.Chumn))
        {
            Assert.IsNotNull(skin.chumnController, skin.skinId + ": đủ ảnh mà chưa có controller" + SetupHint);

            string frames = SkinArtMath.SkinFolder(skin.skinId) + "/" + SkinArtMath.FramesFolder;
            foreach (string path in Directory.GetFiles(frames, "*.png"))
            {
                string assetPath = path.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                Assert.AreEqual(FilterMode.Point, importer.filterMode, assetPath + ": phải Point");
                Assert.IsFalse(importer.mipmapEnabled, assetPath + ": không mipmap");

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                Assert.AreEqual(SkinArtMath.FeetBelowPivot, -sprite.bounds.min.y * SkinArtMath.VisualScale, 0.03f, assetPath + ": chân 1.0 dưới pivot");

                if (!Path.GetFileName(assetPath).StartsWith("attack"))
                    Assert.AreEqual(idleHeight, InkHeight(sprite), PixelWorld.CellSize * 1.5f, assetPath + ": cao bằng hình đứng yên");
            }
        }
    }

    [Test]
    public void ArtSkins_ControllerOverridesFiveClips()
    {
        foreach (SkinSettings skin in SkinsWithArt(SkinTarget.Chumn))
        {
            var controller = skin.chumnController as AnimatorOverrideController;
            Assert.IsNotNull(controller, skin.skinId + ": phải là AnimatorOverrideController" + SetupHint);

            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            controller.GetOverrides(overrides);

            foreach (string path in DefaultClips)
            {
                AnimationClip original = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                AnimationClip skinClip = overrides.FirstOrDefault(o => o.Key == original).Value;
                Assert.IsNotNull(skinClip, skin.skinId + ": chưa thay " + original.name);
                Assert.AreEqual(Keys(original).Length, Keys(skinClip).Length, skinClip.name + ": cùng số khung clip gốc");
                Assert.AreEqual(original.frameRate, skinClip.frameRate, 0.01f, skinClip.name + ": cùng nhịp clip gốc");
                Assert.IsTrue(Keys(skinClip).All(s => s != null && AssetDatabase.GetAssetPath(s).StartsWith(SkinArtMath.SkinFolder(skin.skinId))), skinClip.name + ": phải dùng khung của skin");
            }
        }
    }

    [Test]
    public void ArtShips_SameShapeAsDefault()
    {
        Color32[] full = ReadPixels("Assets/Art/Ship/SpaceShip.png", out _, out _);
        var original = new Color32[SkinArtMath.ShipWidth * SkinArtMath.ShipSpriteHeight];
        System.Array.Copy(full, 0, original, 0, original.Length);

        foreach (SkinSettings skin in SkinsWithArt(SkinTarget.Ship))
        {
            if (skin.shipSprite == null)
                continue;

            Sprite sprite = skin.shipSprite;
            Assert.AreEqual(new Vector2(SkinArtMath.ShipWidth, SkinArtMath.ShipSpriteHeight), sprite.rect.size, skin.skinId + ": cùng khổ sprite tàu gốc");
            Assert.AreEqual(sprite.rect.size / 2f, sprite.pivot, skin.skinId + ": pivot giữa như tàu gốc");
            Assert.AreEqual(100f, sprite.pixelsPerUnit, 0.01f);

            Color32[] pixels = ReadPixels(AssetDatabase.GetAssetPath(sprite), out _, out _);
            Assert.GreaterOrEqual(SkinArtMath.SilhouetteOverlap(pixels, original, SkinArtMath.AlphaThreshold), SkinArtMath.MinShipOverlap, skin.skinId + ": phải trùng dáng tàu gốc");
        }
    }

    [Test]
    public void ArtSkins_PreviewIsOwnArt()
    {
        string classicPose = Path.GetFileName(AssetDatabase.GetAssetPath(LoadAll().Select(s => s.Settings).First(s => s.isDefault && s.target == SkinTarget.Chumn).previewSprite));
        foreach (SkinSettings skin in SkinsWithArt(SkinTarget.Chumn))
        {
            string preview = AssetDatabase.GetAssetPath(skin.previewSprite);
            Assert.IsTrue(preview.StartsWith(SkinArtMath.SkinFolder(skin.skinId)), skin.skinId + ": xem trước bằng hình skin");
            Assert.AreEqual(classicPose, Path.GetFileName(preview), skin.skinId + ": xem trước cùng dáng CLASSIC" + SetupHint);
        }

        foreach (SkinSettings skin in SkinsWithArt(SkinTarget.Ship).Where(s => s.shipSprite != null))
            Assert.AreSame(skin.shipSprite, skin.previewSprite, skin.skinId + ": xem trước bằng tàu skin");
    }
}
