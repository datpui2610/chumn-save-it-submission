using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnUiTheme
{
    public const string KitSheetPath = "Assets/Art/UI/ui_kit.png";
    public const string KitFolder = "Assets/Art/UI/Kit";
    public const string FallbackFolder = "Assets/Art/UI/Kit/Fallback";

    public const string FontFolder = "Assets/Fonts";
    public const string RegularTtfPath = "Assets/Fonts/ChakraPetch-Regular.ttf";
    public const string BoldTtfPath = "Assets/Fonts/ChakraPetch-Bold.ttf";
    public const string RegularFontPath = "Assets/Fonts/ChakraPetch-Regular SDF.asset";
    public const string BoldFontPath = "Assets/Fonts/ChakraPetch-Bold SDF.asset";
    public const string LiberationFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    private const string HudOutlineSuffix = "HUD Outline";

    private static readonly HashSet<string> warned = new HashSet<string>();

    public static void ResetWarnings()
    {
        warned.Clear();
    }

    public static void WarnOnce(string key, string message)
    {
        if (warned.Add(key))
            Debug.LogWarning("[Chumn UI] " + message);
    }

    public static TMP_FontAsset BoldFont => LoadFont(BoldFontPath);
    public static TMP_FontAsset RegularFont => LoadFont(RegularFontPath);

    private static TMP_FontAsset LoadFont(string path)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font != null)
            return font;

        WarnOnce(path, "Chưa có " + path + " → chữ tạm dùng LiberationSans (tải Orbitron rồi chạy Tools > Chumn UI > Apply All UI Style).");
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationFontPath);
    }

    public static TMP_Text StyleText(TMP_Text text, float size, bool bold, Color color, bool hudOutline)
    {
        TMP_FontAsset font = bold ? BoldFont : RegularFont;
        if (font != null)
        {
            text.font = font;
            text.fontSharedMaterial = hudOutline
                ? GetTextMaterial(font, HudOutlineSuffix, UiPalette.TextOutline, UiPalette.OutlineWidth)
                : font.material;
        }

        text.fontSize = size;
        text.fontStyle = FontStyles.Normal;
        text.color = color;
        EditorUtility.SetDirty(text);
        return text;
    }

    public static Material GetTextMaterial(TMP_FontAsset font, string suffix, Color outlineColor, float outlineWidth)
    {
        string path = FontFolder + "/" + font.name + " " + suffix + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            EnsureFolder(FontFolder);
            material = new Material(font.material) { name = font.name + " " + suffix };
            AssetDatabase.CreateAsset(material, path);
        }

        material.mainTexture = font.atlasTexture;
        material.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
        if (outlineWidth > 0f) material.EnableKeyword(ShaderUtilities.Keyword_Outline);
        else material.DisableKeyword(ShaderUtilities.Keyword_Outline);
        EditorUtility.SetDirty(material);
        return material;
    }

    public static Material GetTextMaterial(TMP_FontAsset font, string suffix, Color outlineColor, float outlineWidth, float faceDilate)
    {
        Material material = GetTextMaterial(font, suffix, outlineColor, outlineWidth);
        material.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
        EditorUtility.SetDirty(material);
        return material;
    }

    public const string CleanPanelPath = KitFolder + "/Generated/panel_clean.png";

    public static Sprite CleanPanel()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(CleanPanelPath);
        if (existing != null)
            return existing;

        EnsureFolder(KitFolder + "/Generated");
        var texture = new Texture2D(PanelFrameArt.Width, PanelFrameArt.Height, TextureFormat.RGBA32, false);
        texture.SetPixels32(PanelFrameArt.Paint());
        texture.Apply();
        System.IO.File.WriteAllBytes(CleanPanelPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        float b = PanelFrameArt.SliceBorder;
        ImportSprite(CleanPanelPath, new Vector4(b, b, b, b));
        return AssetDatabase.LoadAssetAtPath<Sprite>(CleanPanelPath);
    }

    public static bool IsCleanButton(string piece)
    {
        return piece == "btn_cyan" || piece == "btn_dark" || piece == "btn_green" || piece == "btn_gold";
    }

    public static Sprite CleanButton(string piece)
    {
        string path = KitFolder + "/Generated/" + piece + ".png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
            return existing;

        EnsureFolder(KitFolder + "/Generated");
        var texture = new Texture2D(ButtonFrameArt.Width, ButtonFrameArt.Height, TextureFormat.RGBA32, false);
        texture.SetPixels32(ButtonFrameArt.Paint(piece));
        texture.Apply();
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        ImportSprite(path, new Vector4(ButtonFrameArt.SliceBorderX, ButtonFrameArt.SliceBorderY, ButtonFrameArt.SliceBorderX, ButtonFrameArt.SliceBorderY));
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public static Sprite Kit(string piece)
    {
        if (piece == "panel")
            return CleanPanel();
        if (IsCleanButton(piece))
            return CleanButton(piece);

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KitFolder + "/" + piece + ".png");
        if (sprite != null)
            return sprite;

        WarnOnce("kit:" + piece, "Thiếu mảnh kit \"" + piece + "\" → dùng bản vẽ bằng code (tạo ảnh theo WORKING/ui-kit-prompt_v01.md rồi chạy lại).");
        return GetOrCreateFallback(piece);
    }

    public static Image ApplyKit(Image image, string piece)
    {
        return ApplyKit(image, piece, Color.white);
    }

    public static Image ApplyKit(Image image, string piece, Color tint)
    {
        image.sprite = Kit(piece);
        image.type = UiKitSpec.IsSliced(piece) ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = tint;
        EditorUtility.SetDirty(image);
        return image;
    }

    public static void FitBorder(Image image)
    {
        if (image.sprite == null || image.type != Image.Type.Sliced)
            return;

        Vector4 b = image.sprite.border;
        Rect rect = image.rectTransform.rect;
        float multiplier = 1f;

        if (rect.height > 0f && b.y + b.w > 0f)
            multiplier = Mathf.Max(multiplier, (b.y + b.w) / (rect.height * 0.8f));
        if (rect.width > 0f && b.x + b.z > 0f)
            multiplier = Mathf.Max(multiplier, (b.x + b.z) / (rect.width * 0.8f));

        image.pixelsPerUnitMultiplier = multiplier;
        EditorUtility.SetDirty(image);
    }

    private static Sprite GetOrCreateFallback(string piece)
    {
        string path = FallbackFolder + "/" + piece + ".png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
            return existing;

        Texture2D tex = CreateFallbackTexture(piece);
        try
        {
            Directory.CreateDirectory(FallbackFolder);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            ImportSprite(path, UiKitSpec.GetBorder(piece, tex.width, tex.height));
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Texture2D CreateFallbackTexture(string piece)
    {
        Color panel = UiPalette.PanelFill;
        Color darkPanel = Color.Lerp(panel, Color.black, 0.3f);
        darkPanel.a = 1f;

        switch (piece)
        {
            case "panel": return UiFallbackSprites.CreateFrame(192, 192, 6, 18, UiPalette.Neon, panel);
            case "card": return UiFallbackSprites.CreateFrame(128, 128, 3, 10, UiPalette.Neon, Color.Lerp(panel, UiPalette.Neon, 0.08f));
            case "slot": return UiFallbackSprites.CreateFrame(96, 96, 4, 10, UiPalette.Neon, darkPanel);
            case "pill": return UiFallbackSprites.CreateFrame(160, 56, 3, 28, UiPalette.Neon, panel);
            case "btn_cyan": return UiFallbackSprites.CreateFrame(192, 72, 4, 16, UiPalette.Neon, UiPalette.NeonDeep);
            case "btn_gold": return UiFallbackSprites.CreateFrame(192, 72, 4, 16, UiPalette.Gold, Color.Lerp(UiPalette.Gold, Color.black, 0.35f));
            case "btn_green": return UiFallbackSprites.CreateFrame(192, 72, 4, 16, UiPalette.Go, Color.Lerp(UiPalette.Go, Color.black, 0.45f));
            case "btn_dark": return UiFallbackSprites.CreateFrame(192, 72, 4, 16, UiPalette.Neon, panel);
            case "bar": return UiFallbackSprites.CreateFrame(192, 32, 3, 8, UiPalette.Neon, Color.clear);
            case "btn_close": return DrawCross(UiFallbackSprites.CreateFrame(72, 72, 4, 12, UiPalette.Close, panel), UiPalette.Close);
            case "btn_pause": return DrawPauseBars(UiFallbackSprites.CreateFrame(72, 72, 4, 12, UiPalette.Neon, UiPalette.NeonDeep), Color.white);
            default: return UiFallbackSprites.CreateFrame(256, 8, 0, 4, UiPalette.Neon, UiPalette.Neon);
        }
    }

    private static Texture2D DrawCross(Texture2D tex, Color color)
    {
        int size = tex.width;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = x > size * 0.28f && x < size * 0.72f && y > size * 0.28f && y < size * 0.72f;
                if (inside && (Mathf.Abs(x - y) <= 3 || Mathf.Abs(x + y - size) <= 3))
                    tex.SetPixel(x, y, color);
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawPauseBars(Texture2D tex, Color color)
    {
        int size = tex.width;
        for (int y = Mathf.RoundToInt(size * 0.3f); y < size * 0.7f; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool left = x > size * 0.33f && x < size * 0.45f;
                bool right = x > size * 0.55f && x < size * 0.67f;
                if (left || right)
                    tex.SetPixel(x, y, color);
            }
        }

        tex.Apply();
        return tex;
    }

    public static void ImportSprite(string path, Vector4 border)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    public static void MatchHeight(Canvas canvas)
    {
        CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvas.gameObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        EditorUtility.SetDirty(scaler);
    }

    public static void KeepRectAndReanchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 parentSize)
    {
        Rect rect = UiLayoutMath.GetRect(rt.anchorMin, rt.anchorMax, rt.pivot, rt.anchoredPosition, rt.sizeDelta, parentSize);

        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = rect.size;
        rt.anchoredPosition = rect.position + Vector2.Scale(rect.size, pivot) - Vector2.Scale(anchor, parentSize);
        EditorUtility.SetDirty(rt);
    }

    public static UiButtonFeedback AddFeedback(Button button, bool playClick, bool applyTint)
    {
        UiButtonFeedback feedback = GetOrAdd<UiButtonFeedback>(button.gameObject);

        var so = new SerializedObject(feedback);
        so.FindProperty("playClick").boolValue = playClick;
        so.FindProperty("applyTint").boolValue = applyTint;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (applyTint)
            button.transition = Selectable.Transition.None;

        EditorUtility.SetDirty(button);
        return feedback;
    }

    public static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
