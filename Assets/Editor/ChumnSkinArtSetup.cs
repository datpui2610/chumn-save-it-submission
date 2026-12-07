using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChumnSkinArtSetup
{
    private const string SkinDataFolder = "Assets/Data/Skins";
    private const string ControllerPath = "Assets/Art/Player/Sprites/PlayerVisual.controller";
    private const string ShipGamePath = "Assets/Art/Ship/SpaceShip.png";
    private const int MaxTextureSize = 4096;

    private static readonly (string path, SkinSheet kind, int[] frames)[] Clips =
    {
        ("Assets/Art/Player/Sprites/Player_Idle.anim", SkinSheet.Idle, null),
        ("Assets/Art/Player/Sprites/Player_Run.anim", SkinSheet.Run, null),
        ("Assets/Art/Player/Sprites/Player_JumpRise.anim", SkinSheet.Run, new[] { 3 }),
        ("Assets/Art/Player/Sprites/Player_JumpFall.anim", SkinSheet.Run, new[] { 1 }),
        ("Assets/Art/Player/Sprites/Player_Attack.anim", SkinSheet.Attack, null),
    };

    [MenuItem("Tools/Chumn Skin/Setup Skin Art")]
    private static void SetupMenu()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Skin] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        SkinData[] skins = AssetDatabase.FindAssets("t:SkinData", new[] { SkinDataFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<SkinData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(s => s != null)
            .ToArray();

        if (skins.Length == 0)
        {
            Debug.LogError("[Chumn Skin] Chưa có file skin trong " + SkinDataFolder + ". Chạy Tools > Chumn Chapter > Setup Menu Panels trước.");
            return false;
        }

        Dictionary<string, string> names = SkinSettings.CreateDefaults().ToDictionary(s => s.skinId, s => s.displayName);
        var report = new List<string>();

        foreach (SkinData skin in skins)
        {
            SkinSettings settings = skin.Settings;
            if (names.TryGetValue(settings.skinId, out string name) && settings.displayName != name)
                SetProperty(skin, "settings.displayName", p => p.stringValue = name);

            if (settings.isDefault)
                continue;

            string folder = SkinArtMath.SkinFolder(settings.skinId);
            if (!SkinArtMath.HasCompleteArt(folder, settings.target))
            {
                if (SkinArtMath.IsCodeSkin(folder))
                {
                    report.Add(settings.skinId + ": vẽ bằng code (giữ nguyên)");
                    continue;
                }

                ClearArt(skin, skins);
                report.Add(settings.skinId + ": chưa đủ ảnh → đổi màu như cũ");
                continue;
            }

            bool ok = settings.target == SkinTarget.Chumn ? BuildChumn(skin, folder) : BuildShip(skin, folder);
            if (!ok)
                ClearArt(skin, skins);
            else
                File.Delete(Path.Combine(folder, CodeSkinPainter.MarkerFile));

            report.Add(settings.skinId + (ok ? ": đã dựng từ ảnh" : ": ảnh chưa đạt (xem cảnh báo) → đổi màu như cũ"));
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Chumn Skin] ✅ Xong! " + string.Join("; ", report) + ".");
        return true;
    }

    private static bool BuildChumn(SkinData skin, string folder)
    {
        var built = new Dictionary<SkinSheet, SkinFrames>();

        foreach (SkinSheet kind in new[] { SkinSheet.Idle, SkinSheet.Run, SkinSheet.Attack })
        {
            string sheetPath = folder + "/" + SkinArtMath.GetSheetFile(kind);
            Color32[] sheet = ReadPixels(sheetPath, out int width, out int height);
            if (sheet == null || !IconSheetSlicer.HasTransparency(sheet, 0))
            {
                Debug.LogWarning("[Chumn Skin] " + sheetPath + " không đọc được hoặc nền không trong suốt.");
                return false;
            }

            SkinFrames frames = SkinArtMath.BuildFrames(sheet, width, height, kind);
            if (frames == null)
            {
                Vector2Int grid = SkinArtMath.GetGrid(kind);
                Debug.LogWarning("[Chumn Skin] " + sheetPath + ": không tìm đủ hình (" + grid.x + " cột × " + grid.y + " hàng, các hình không được chạm nhau).");
                return false;
            }

            built[kind] = frames;
        }

        return AssignChumnFrames(skin, folder, built);
    }

    public static bool AssignChumnFrames(SkinData skin, string folder, Dictionary<SkinSheet, SkinFrames> built)
    {
        string skinId = skin.Settings.skinId;
        var sprites = new Dictionary<SkinSheet, Sprite[]>();
        foreach (KeyValuePair<SkinSheet, SkinFrames> pair in built)
            sprites[pair.Key] = WriteFrames(folder, pair.Key, pair.Value);

        string animFolder = folder + "/" + SkinArtMath.AnimFolder;
        Directory.CreateDirectory(animFolder);

        var replaced = new Dictionary<AnimationClip, AnimationClip>();
        foreach ((string path, SkinSheet kind, int[] frames) in Clips)
        {
            AnimationClip original = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (original == null)
            {
                Debug.LogWarning("[Chumn Skin] Thiếu clip gốc " + path + ".");
                return false;
            }

            AnimationClip copy = Object.Instantiate(original);
            EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(copy).First(b => b.propertyName == "m_Sprite");
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(copy, binding);
            Sprite[] source = sprites[kind];
            for (int k = 0; k < keys.Length; k++)
                keys[k].value = frames != null ? source[frames[k % frames.Length]] : source[k % source.Length];
            AnimationUtility.SetObjectReferenceCurve(copy, binding, keys);

            replaced[original] = SaveAsset(copy, animFolder + "/" + skinId + "_" + original.name + ".anim");
        }

        var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (baseController == null)
        {
            Debug.LogWarning("[Chumn Skin] Thiếu " + ControllerPath + ".");
            return false;
        }

        var controller = new AnimatorOverrideController(baseController);
        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(overrides);
        for (int i = 0; i < overrides.Count; i++)
        {
            if (replaced.TryGetValue(overrides[i].Key, out AnimationClip clip))
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, clip);
        }

        controller.ApplyOverrides(overrides);
        AnimatorOverrideController saved = SaveAsset(controller, folder + "/" + skinId + ".overrideController");

        SetProperty(skin, "settings.chumnController", p => p.objectReferenceValue = saved);
        SetProperty(skin, "settings.previewSprite", p => p.objectReferenceValue = sprites[SkinSheet.Run][0]);
        return true;
    }

    private static Sprite[] WriteFrames(string folder, SkinSheet kind, SkinFrames frames)
    {
        string frameFolder = folder + "/" + SkinArtMath.FramesFolder;
        Directory.CreateDirectory(frameFolder);

        var result = new Sprite[frames.frames.Length];
        for (int i = 0; i < frames.frames.Length; i++)
        {
            string path = frameFolder + "/" + kind.ToString().ToLowerInvariant() + "_" + i + ".png";
            WritePng(path, frames.frames[i], frames.width, frames.height);
            ImportSprite(path, frames.pixelsPerUnit, frames.pivot, SpriteMeshType.FullRect);
            result[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        return result;
    }

    private static bool BuildShip(SkinData skin, string folder)
    {
        string shipPath = folder + "/" + SkinArtMath.ShipFile;
        Color32[] raw = ReadPixels(shipPath, out int width, out int height);
        Color32[] full = ReadPixels(ShipGamePath, out int fullWidth, out _);
        if (raw == null || full == null || fullWidth != SkinArtMath.ShipWidth || !IconSheetSlicer.HasTransparency(raw, 0))
        {
            Debug.LogWarning("[Chumn Skin] " + shipPath + " không đọc được hoặc nền không trong suốt.");
            return false;
        }

        var original = new Color32[SkinArtMath.ShipWidth * SkinArtMath.ShipSpriteHeight];
        System.Array.Copy(full, 0, original, 0, original.Length);

        Color32[] ship = SkinArtMath.BuildShip(raw, width, height, original, out float overlap);
        if (ship == null || overlap < SkinArtMath.MinShipOverlap)
        {
            Debug.LogWarning($"[Chumn Skin] {shipPath}: dáng tàu chỉ trùng {overlap:P0} tàu gốc (cần ≥ {SkinArtMath.MinShipOverlap:P0}) → không dùng. Bảo ChatGPT giữ đúng đường viền tàu (câu sửa trong WORKING/skin-art-prompts_v01.md).");
            return false;
        }

        AssignShip(skin, folder, ship);
        Debug.Log($"[Chumn Skin] {skin.Settings.skinId}: tàu trùng dáng {overlap:P1}.");
        return true;
    }

    public static void AssignShip(SkinData skin, string folder, Color32[] ship)
    {
        Directory.CreateDirectory(folder);
        string path = folder + "/" + SkinArtMath.ShipGameFile;
        WritePng(path, ship, SkinArtMath.ShipWidth, SkinArtMath.ShipSpriteHeight);
        ImportSprite(path, 100f, new Vector2(0.5f, 0.5f), SpriteMeshType.Tight);
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

        SetProperty(skin, "settings.shipSprite", p => p.objectReferenceValue = sprite);
        SetProperty(skin, "settings.previewSprite", p => p.objectReferenceValue = sprite);
    }

    private static void ClearArt(SkinData skin, SkinData[] all)
    {
        SkinSettings settings = skin.Settings;
        SetProperty(skin, "settings.chumnController", p => p.objectReferenceValue = null);
        SetProperty(skin, "settings.shipSprite", p => p.objectReferenceValue = null);

        string preview = AssetDatabase.GetAssetPath(settings.previewSprite);
        if (settings.previewSprite == null || preview.StartsWith(SkinArtMath.SkinArtRoot))
        {
            SkinData fallback = all.FirstOrDefault(s => s.Settings.isDefault && s.Settings.target == settings.target);
            if (fallback != null)
                SetProperty(skin, "settings.previewSprite", p => p.objectReferenceValue = fallback.Settings.previewSprite);
        }
    }

    private static void SetProperty(SkinData skin, string path, System.Action<SerializedProperty> set)
    {
        var so = new SerializedObject(skin);
        SerializedProperty property = so.FindProperty(path);
        if (property == null)
        {
            Debug.LogWarning("[Chumn Skin] SkinData thiếu trường " + path + ".");
            return;
        }

        set(property);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(skin);
    }

    private static T SaveAsset<T>(T asset, string path) where T : Object
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        EditorUtility.CopySerialized(asset, existing);
        existing.name = Path.GetFileNameWithoutExtension(path);
        Object.DestroyImmediate(asset);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static Color32[] ReadPixels(string path, out int width, out int height)
    {
        width = height = 0;
        if (!File.Exists(path))
            return null;

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(path)))
                return null;

            width = texture.width;
            height = texture.height;
            return texture.GetPixels32();
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }

    private static void WritePng(string path, Color32[] pixels, int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static void ImportSprite(string path, float pixelsPerUnit, Vector2 pivot, SpriteMeshType meshType)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = MaxTextureSize;
        importer.spritePixelsPerUnit = pixelsPerUnit;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = meshType;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }
}
