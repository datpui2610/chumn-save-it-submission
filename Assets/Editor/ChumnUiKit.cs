using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class ChumnUiKit
{
    private const byte AlphaThreshold = 16;
    private const int MinComponentSize = 64;
    private const int Padding = 4;

    [MenuItem("Tools/Chumn UI/Import UI Kit")]
    private static void ImportMenu()
    {
        Import();
    }

    public static bool Import()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI Kit] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        ChumnUiTheme.ResetWarnings();

        string regular = ImportFont(ChumnUiTheme.RegularTtfPath, ChumnUiTheme.RegularFontPath);
        string bold = ImportFont(ChumnUiTheme.BoldTtfPath, ChumnUiTheme.BoldFontPath);
        SetTmpDefaultFont(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChumnUiTheme.BoldFontPath));
        string kit = ImportKit();

        Debug.Log("[Chumn UI Kit] " + kit + " Font Regular: " + regular + ", Bold: " + bold + ".");
        return true;
    }

    private static void SetTmpDefaultFont(TMP_FontAsset font)
    {
        if (font == null || TMP_Settings.instance == null)
            return;

        var so = new SerializedObject(TMP_Settings.instance);
        SerializedProperty property = so.FindProperty("m_defaultFontAsset");
        if (property == null || property.objectReferenceValue == font)
            return;

        property.objectReferenceValue = font;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(TMP_Settings.instance);
        AssetDatabase.SaveAssets();
    }

    private static string ImportFont(string ttfPath, string assetPath)
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
            return "có sẵn";

        Font source = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (source == null)
        {
            ChumnUiTheme.WarnOnce(ttfPath, "Chưa có " + ttfPath + " → chữ dùng LiberationSans. Tải Chakra Petch: github.com/google/fonts → ofl/chakrapetch, "
                + "chép ChakraPetch-Regular.ttf + ChakraPetch-Bold.ttf vào Assets/Fonts/ (OFL.txt → Assets/StreamingAssets/Licenses/OFL-ChakraPetch.txt) rồi chạy lại.");
            return "thiếu .ttf";
        }

        string name = Path.GetFileNameWithoutExtension(assetPath);
        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        font.name = name;
        AssetDatabase.CreateAsset(font, assetPath);

        font.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);

        TMP_FontAsset liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChumnUiTheme.LiberationFontPath);
        if (liberation != null)
            font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { liberation };

        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return "vừa tạo";
    }

    private static string ImportKit()
    {
        if (!File.Exists(ChumnUiTheme.KitSheetPath))
        {
            ChumnUiTheme.WarnOnce(ChumnUiTheme.KitSheetPath, "Chưa có " + ChumnUiTheme.KitSheetPath + " → các mảnh dùng bản vẽ bằng code (prompt: WORKING/ui-kit-prompt_v01.md).");
            return "Kit: chưa có ảnh.";
        }

        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!sheet.LoadImage(File.ReadAllBytes(ChumnUiTheme.KitSheetPath)))
            {
                ChumnUiTheme.WarnOnce("kit-read", "Không đọc được " + ChumnUiTheme.KitSheetPath + ".");
                return "Kit: không đọc được ảnh.";
            }

            Color32[] pixels = sheet.GetPixels32();
            if (!IconSheetSlicer.HasTransparency(pixels, AlphaThreshold))
            {
                ChumnUiTheme.WarnOnce("kit-alpha", "Ảnh kit không có nền trong suốt (bảo ChatGPT vẽ lại với transparent background) → dùng bản vẽ bằng code.");
                return "Kit: ảnh không trong suốt.";
            }

            RectInt[] rects = IconSheetSlicer.SliceGrid(pixels, sheet.width, sheet.height, UiKitSpec.Columns, UiKitSpec.Rows, AlphaThreshold, MinComponentSize);
            Directory.CreateDirectory(ChumnUiTheme.KitFolder);

            for (int i = 0; i < rects.Length; i++)
            {
                string piece = UiKitSpec.PieceNames[i];
                if (rects[i].width <= 0)
                {
                    ChumnUiTheme.WarnOnce("kit-empty:" + piece, "Ô số " + (i + 1) + " (" + piece + ") trên ảnh kit trống / lệch ô → mảnh này dùng bản vẽ bằng code.");
                    continue;
                }

                RectInt r = Pad(rects[i], sheet.width, sheet.height);
                var crop = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false);
                Color[] cropPixels = sheet.GetPixels(r.x, r.y, r.width, r.height);
                for (int p = 0; p < cropPixels.Length; p++)
                {
                    cropPixels[p].a = UiKitSpec.SnapAlpha(cropPixels[p].a);
                    if (UiTone.ShouldMute(piece))
                        cropPixels[p] = UiTone.Mute(cropPixels[p]);
                }

                crop.SetPixels(cropPixels);
                crop.Apply();

                string path = ChumnUiTheme.KitFolder + "/" + piece + ".png";
                File.WriteAllBytes(path, crop.EncodeToPNG());
                Object.DestroyImmediate(crop);

                ChumnUiTheme.ImportSprite(path, UiKitSpec.GetBorder(piece, r.width, r.height));
            }

            return "Kit: " + rects.Count(rect => rect.width > 0) + " / " + rects.Length + " mảnh.";
        }
        finally
        {
            Object.DestroyImmediate(sheet);
        }
    }

    private static RectInt Pad(RectInt r, int width, int height)
    {
        int xMin = Mathf.Max(0, r.xMin - Padding);
        int yMin = Mathf.Max(0, r.yMin - Padding);
        int xMax = Mathf.Min(width, r.xMax + Padding);
        int yMax = Mathf.Min(height, r.yMax + Padding);
        return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
    }
}
