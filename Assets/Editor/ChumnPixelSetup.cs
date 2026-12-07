using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChumnPixelSetup
{
    public const string OriginalsFolder = "WORKING/pixel-originals";
    public const string ManifestPath = OriginalsFolder + "/manifest.txt";
    private const string PlayerArtFolder = "Assets/Art/Player/";
    private const int PlayerPalette = 24;
    private const int OtherPalette = 32;
    private const byte GlowAlphaThreshold = 40;
    private const float ScaleConflictTolerance = 0.05f;

    public static readonly string[] ImportTargets =
    {
        "Assets/Art/Ship/SpaceShip.png",
        "Assets/Art/Meteors/MeteorAssets.png",
        "Assets/Art/VFX/Impact.png",
        "Assets/Art/VFX/ImpactMeteor.png",
        "Assets/Art/Backgrounds/Background 1.png",
        "Assets/Art/Player/Sprites/Player_Idle.png",
        "Assets/Art/Player/Sprites/Run/run_0.png",
        "Assets/Art/Player/Sprites/Run/run_1.png",
        "Assets/Art/Player/Sprites/Run/run_2.png",
        "Assets/Art/Player/Sprites/Run/run_3.png",
        "Assets/Art/Player/Sprites/ChatGPT Image 17_01_59 8 thg 9, 2026.png",
        "Assets/Art/VFX/VFX_Bullet.png",
        "Assets/Art/VFX/VFX_Capsule.png",
        "Assets/Art/VFX/VFX_SoftCircle.png",
        "Assets/Art/Backgrounds/chapter2_atmosphere.png",
        "Assets/Art/Backgrounds/chapter3_landing.png",
    };

    private static readonly string[] ImportOnly =
    {
        "Assets/Art/Ship/SpaceShip.png",
        "Assets/Art/Backgrounds/Background 1.png",
        "Assets/Art/Backgrounds/chapter2_atmosphere.png",
        "Assets/Art/Backgrounds/chapter3_landing.png",
    };

    private static readonly string[] ScannedPrefabs =
    {
        "Assets/Prefabs/Meteors/Meteor.prefab",
        "Assets/Prefabs/Meteors/MeteorSmall.prefab",
        "Assets/Prefabs/Meteors/MeteorBig.prefab",
        "Assets/Prefabs/Meteors/MeteorBoss.prefab",
        "Assets/Prefabs/Effects/ExplosionSmall.prefab",
        "Assets/Prefabs/Effects/Impact.prefab",
        "Assets/Prefabs/Effects/ImpactBig.prefab",
        "Assets/Prefabs/Effects/ImpactMedium.prefab",
        "Assets/Prefabs/Weapons/Bullet.prefab",
    };

    [MenuItem("Tools/Chumn Pixel/Pixelate Game Sprites")]
    private static void Menu()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Pixel] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        if (Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include) == null)
        {
            Debug.LogError("[Chumn Pixel] Mở scene Game rồi chạy lại (cần PlayerVisual, Drone, Tên lửa để đo scale).");
            return false;
        }

        int imported = ApplyImportSettings();
        Dictionary<Sprite, Vector2> scales = ChooseScales(CollectSpriteScales(), out List<string> conflicts);

        Directory.CreateDirectory(OriginalsFolder);
        var manifest = new StringBuilder();
        int textures = 0, sprites = 0;

        foreach (IGrouping<string, KeyValuePair<Sprite, Vector2>> group in scales.GroupBy(pair => AssetDatabase.GetAssetPath(pair.Key)))
        {
            string path = group.Key;
            if (string.IsNullOrEmpty(path) || ImportOnly.Contains(path) || !path.EndsWith(".png"))
                continue;

            sprites += PixelateTexture(path, group.ToList(), manifest);
            textures++;
        }

        ApplyPixelParticles();
        EnsureItemSprites();
        EnsureWorldSprites();
        File.WriteAllText(ManifestPath, manifest.ToString());
        AssetDatabase.Refresh();

        foreach (string conflict in conflicts)
            Debug.LogWarning("[Chumn Pixel] Sprite vẽ ở nhiều scale: " + conflict);

        Debug.Log("[Chumn Pixel] ✅ Xong! Nhập Point " + imported + " ảnh, pixel hóa " + sprites + " sprite trong " + textures + " ảnh (bản gốc ở " + OriginalsFolder + "). Xung đột scale: " + conflicts.Count + ".");
        return true;
    }

    public const string PixelSquarePath = "Assets/Art/VFX/VFX_PixelSquare.png";
    public const string PixelParticleMaterialPath = "Assets/Art/VFX/M_VFX_PixelSquare.mat";
    private const string MeteorFireTrailPrefab = "Assets/Prefabs/Effects/FireTrail.prefab";
    private const int FireTrailCells = 4;

    public static Texture2D EnsurePixelSquare()
    {
        if (!File.Exists(PixelSquarePath))
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
            File.WriteAllBytes(PixelSquarePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PixelSquarePath);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(PixelSquarePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PixelSquarePath);
    }

    private static Material EnsurePixelParticleMaterial(Texture2D square)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(PixelParticleMaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, PixelParticleMaterialPath);
        }

        material.mainTexture = square;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ApplyPixelParticles()
    {
        Material material = EnsurePixelParticleMaterial(EnsurePixelSquare());
        GameObject prefab = PrefabUtility.LoadPrefabContents(MeteorFireTrailPrefab);
        try
        {
            foreach (ParticleSystemRenderer renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                renderer.sharedMaterial = material;

            foreach (ParticleSystem particles in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particles.main;
                main.scalingMode = ParticleSystemScalingMode.Shape;
                main.startSize = FireTrailCells * PixelWorld.CellSize;
            }

            PrefabUtility.SaveAsPrefabAsset(prefab, MeteorFireTrailPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    public const string ItemFolder = "Assets/Art/Items";
    private const float ItemWorldSize = 1.2f;
    private const int ItemPalette = 16;

    public static (Sprite doubleCoin, Sprite repair) EnsureItemSprites()
    {
        Directory.CreateDirectory(ItemFolder);
        Sprite doubleCoin = MakeItemSprite("Assets/Art/UI/ShopIcons/icon_coin_bonus.png", ItemFolder + "/item_double_coin.png");
        Sprite repair = MakeItemSprite("Assets/Art/UI/ShopIcons/icon_planet_repair.png", ItemFolder + "/item_repair.png");
        return (doubleCoin, repair);
    }

    public static (Sprite drone, Sprite missile) EnsureWorldSprites()
    {
        Directory.CreateDirectory(ItemFolder);
        Sprite drone = MakeItemSprite("Assets/Art/UI/ShopIcons/icon_drone.png", ItemFolder + "/drone_world.png", DroneSkill.WorldWidth);
        Sprite missile = MakeItemSprite("Assets/Art/UI/ShopIcons/icon_missile.png", ItemFolder + "/missile_world.png", HomingMissile.WorldWidth);
        return (drone, missile);
    }

    private static Sprite MakeItemSprite(string iconPath, string outputPath, float worldWidth = ItemWorldSize)
    {
        if (!File.Exists(iconPath))
            return null;

        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(iconPath)))
                return null;

            int columns = Mathf.Max(1, Mathf.RoundToInt(worldWidth / PixelWorld.CellSize));
            int rows = Mathf.Max(1, Mathf.RoundToInt(columns * (float)source.height / source.width));
            Color32[] cells = PixelArtGrid.Downsample(source.GetPixels32(), source.width, source.height, columns, rows);
            cells = PixelArtGrid.ReducePalette(cells, ItemPalette);

            var output = new Texture2D(columns, rows, TextureFormat.RGBA32, false);
            output.SetPixels32(cells);
            output.Apply();
            File.WriteAllBytes(outputPath, output.EncodeToPNG());
            Object.DestroyImmediate(output);
        }
        finally
        {
            Object.DestroyImmediate(source);
        }

        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(outputPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 1f / PixelWorld.CellSize;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(outputPath);
    }

    private static int ApplyImportSettings()
    {
        int count = 0;
        foreach (string path in ImportTargets)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            if (Mathf.Max(width, height) > importer.maxTextureSize)
                importer.maxTextureSize = 4096;

            importer.SaveAndReimport();
            count++;
        }

        return count;
    }

    private static Dictionary<Sprite, List<Vector2>> CollectSpriteScales()
    {
        var result = new Dictionary<Sprite, List<Vector2>>();

        foreach (string prefabPath in ScannedPrefabs)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
                CollectFrom(prefab.transform, result);
        }

        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (player != null && player.playerVisual != null)
            CollectFrom(player.playerVisual.transform, result);

        return result;
    }

    private static void CollectFrom(Transform root, Dictionary<Sprite, List<Vector2>> result)
    {
        foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.sprite != null)
                Add(result, renderer.sprite, renderer.transform.lossyScale);
        }

        foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
        {
            if (animator.runtimeAnimatorController == null)
                continue;

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    Transform target = string.IsNullOrEmpty(binding.path) ? animator.transform : animator.transform.Find(binding.path);
                    Vector2 scale = target != null ? (Vector2)target.lossyScale : (Vector2)animator.transform.lossyScale;

                    foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                    {
                        if (key.value is Sprite sprite)
                            Add(result, sprite, scale);
                    }
                }
            }
        }
    }

    private static void Add(Dictionary<Sprite, List<Vector2>> result, Sprite sprite, Vector2 scale)
    {
        if (!result.TryGetValue(sprite, out List<Vector2> list))
            result[sprite] = list = new List<Vector2>();

        list.Add(new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
    }

    private static Dictionary<Sprite, Vector2> ChooseScales(Dictionary<Sprite, List<Vector2>> all, out List<string> conflicts)
    {
        conflicts = new List<string>();
        var chosen = new Dictionary<Sprite, Vector2>();

        foreach (KeyValuePair<Sprite, List<Vector2>> pair in all)
        {
            var groups = new List<(Vector2 scale, int count)>();
            foreach (Vector2 scale in pair.Value)
            {
                int i = groups.FindIndex(g => Similar(g.scale, scale));
                if (i >= 0) groups[i] = (groups[i].scale, groups[i].count + 1);
                else groups.Add((scale, 1));
            }

            groups.Sort((a, b) => b.count.CompareTo(a.count));
            chosen[pair.Key] = groups[0].scale;

            if (groups.Count > 1)
                conflicts.Add(pair.Key.name + " (" + string.Join(", ", groups.Select(g => g.scale.ToString("0.##") + " ×" + g.count)) + ") → dùng " + groups[0].scale.ToString("0.##"));
        }

        return chosen;
    }

    private static bool Similar(Vector2 a, Vector2 b)
    {
        return Mathf.Abs(a.x - b.x) <= ScaleConflictTolerance * Mathf.Max(a.x, b.x)
            && Mathf.Abs(a.y - b.y) <= ScaleConflictTolerance * Mathf.Max(a.y, b.y);
    }

    private static int PixelateTexture(string path, List<KeyValuePair<Sprite, Vector2>> sprites, StringBuilder manifest)
    {
        string original = Path.Combine(OriginalsFolder, Path.GetFileName(path));
        if (!File.Exists(original))
            File.Copy(path, original);

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(original)))
            {
                Debug.LogError("[Chumn Pixel] Không đọc được " + original);
                return 0;
            }

            int width = texture.width, height = texture.height;
            Color32[] pixels = texture.GetPixels32();
            bool isPlayer = path.StartsWith(PlayerArtFolder);
            if (isPlayer)
                pixels = RunFrameSheet.RemoveSoftGlow(pixels, GlowAlphaThreshold);

            foreach (KeyValuePair<Sprite, Vector2> pair in sprites)
            {
                Sprite sprite = pair.Key;
                RectInt rect = ToSourceRect(sprite, width, height);
                Vector2Int cell = PixelWorld.GetTexelsPerCell(sprite.pixelsPerUnit * SourceScale(sprite, width), pair.Value);

                PixelArtGrid.PixelateRect(pixels, width, height, rect, cell.x, cell.y, isPlayer ? PlayerPalette : OtherPalette);
                manifest.AppendLine(string.Join("|", path, sprite.name, rect.x, rect.y, rect.width, rect.height, cell.x, cell.y));
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return sprites.Count;
    }

    private static float SourceScale(Sprite sprite, int sourceWidth)
    {
        return sprite.texture != null && sprite.texture.width > 0 ? (float)sourceWidth / sprite.texture.width : 1f;
    }

    private static RectInt ToSourceRect(Sprite sprite, int sourceWidth, int sourceHeight)
    {
        float k = SourceScale(sprite, sourceWidth);
        Rect r = sprite.rect;
        int x = Mathf.Clamp(Mathf.RoundToInt(r.x * k), 0, sourceWidth);
        int y = Mathf.Clamp(Mathf.RoundToInt(r.y * k), 0, sourceHeight);
        int w = Mathf.Clamp(Mathf.RoundToInt(r.width * k), 0, sourceWidth - x);
        int h = Mathf.Clamp(Mathf.RoundToInt(r.height * k), 0, sourceHeight - y);
        return new RectInt(x, y, w, h);
    }
}
