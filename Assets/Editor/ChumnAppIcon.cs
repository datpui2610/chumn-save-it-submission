using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class ChumnAppIcon
{
    public const string IconPath = "Assets/Art/UI/app_icon.png";

    [MenuItem("Tools/Chumn UI/Apply App Icon")]
    public static void Apply()
    {
        if (!File.Exists(IconPath))
        {
            Debug.LogWarning("[Chumn UI] Chưa có " + IconPath + " → game vẫn dùng icon mặc định của Unity (prompt: WORKING/release-art-prompts_v01.md).");
            return;
        }

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null)
        {
            Debug.LogWarning("[Chumn UI] Không đọc được " + IconPath + ".");
            return;
        }

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("[Chumn UI] ✅ Đã đặt icon game từ " + IconPath + ".");
    }
}
