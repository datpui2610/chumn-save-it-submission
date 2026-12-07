using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChumnCodeSkinSetup
{
    private const string SkinDataFolder = "Assets/Data/Skins";
    private const string ShipGamePath = "Assets/Art/Ship/SpaceShip.png";

    private static readonly (SkinSheet kind, string path)[] ChumnSources =
    {
        (SkinSheet.Idle, "WORKING/skin-reference/idle_reference.png"),
        (SkinSheet.Run, "Assets/Art/Player/Sprites/run_cycle.png"),
        (SkinSheet.Attack, "WORKING/skin-reference/attack_reference.png"),
    };

    [MenuItem("Tools/Chumn Skin/Generate Code Skins")]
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

        Dictionary<SkinSheet, SkinFrames> defaults = BuildDefaultFrames();
        if (defaults == null)
            return false;

        var report = new List<string>();
        foreach (SkinData skin in skins)
        {
            SkinSettings settings = skin.Settings;
            CodeSkin style = CodeSkinPainter.ForSkinId(settings.skinId);
            if (style == CodeSkin.None || settings.isDefault)
                continue;

            string folder = SkinArtMath.SkinFolder(settings.skinId);
            if (SkinArtMath.HasCompleteArt(folder, settings.target))
            {
                report.Add(settings.skinId + ": đã có ảnh ChatGPT → bỏ qua");
                continue;
            }

            Directory.CreateDirectory(folder);
            bool ok = settings.target == SkinTarget.Chumn ? PaintChumn(skin, folder, style, defaults) : PaintShip(skin, folder, style);
            if (!ok)
            {
                report.Add(settings.skinId + ": lỗi (xem cảnh báo)");
                continue;
            }

            File.WriteAllText(Path.Combine(folder, CodeSkinPainter.MarkerFile),
                "Skin vẽ bằng code (" + style + ") — Tools > Chumn Skin > Generate Code Skins.\n" +
                "Muốn thay bằng ảnh ChatGPT: lưu ảnh vào thư mục này (WORKING/skin-art-prompts_v02.md) rồi chạy Tools > Chumn Skin > Setup Skin Art.\n");
            report.Add(settings.skinId + ": " + style);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Chumn Skin] ✅ Vẽ bằng code xong! " + string.Join("; ", report) + ".");
        return true;
    }

    private static Dictionary<SkinSheet, SkinFrames> BuildDefaultFrames()
    {
        var result = new Dictionary<SkinSheet, SkinFrames>();
        foreach ((SkinSheet kind, string path) in ChumnSources)
        {
            Color32[] sheet = ReadPixels(path, out int width, out int height);
            SkinFrames frames = sheet != null ? SkinArtMath.BuildFrames(sheet, width, height, kind) : null;
            if (frames == null)
            {
                Debug.LogError("[Chumn Skin] Không dựng được khung gốc từ " + path + ".");
                return null;
            }

            result[kind] = frames;
        }

        return result;
    }

    private static bool PaintChumn(SkinData skin, string folder, CodeSkin style, Dictionary<SkinSheet, SkinFrames> defaults)
    {
        var painted = new Dictionary<SkinSheet, SkinFrames>();
        foreach (KeyValuePair<SkinSheet, SkinFrames> pair in defaults)
        {
            SkinFrames source = pair.Value;
            int cell = PixelWorld.GetTexelsPerCell(source.pixelsPerUnit, SkinArtMath.VisualScale);
            var frames = new Color32[source.frames.Length][];

            for (int i = 0; i < frames.Length; i++)
            {
                Color32[] cells = CodeSkinPainter.ToCells(source.frames[i], source.width, source.height, cell, out int columns, out int rows);
                Color32[] skinCells = CodeSkinPainter.PaintChumn(cells, columns, rows, style);
                frames[i] = CodeSkinPainter.FromCells(skinCells, columns, rows, cell, source.width, source.height);
            }

            painted[pair.Key] = new SkinFrames
            {
                frames = frames,
                width = source.width,
                height = source.height,
                pixelsPerUnit = source.pixelsPerUnit,
                pivot = source.pivot,
            };
        }

        return ChumnSkinArtSetup.AssignChumnFrames(skin, folder, painted);
    }

    private static bool PaintShip(SkinData skin, string folder, CodeSkin style)
    {
        Color32[] full = ReadPixels(ShipGamePath, out int width, out int height);
        if (full == null || width != SkinArtMath.ShipWidth)
        {
            Debug.LogWarning("[Chumn Skin] Không đọc được " + ShipGamePath + ".");
            return false;
        }

        Color32[] cells = CodeSkinPainter.ToCells(full, width, height, SkinArtMath.ShipCellSize, out int columns, out int rows);
        Color32[] painted = CodeSkinPainter.FromCells(CodeSkinPainter.PaintShip(cells, columns, rows, style), columns, rows, SkinArtMath.ShipCellSize, width, height);

        var ship = new Color32[SkinArtMath.ShipWidth * SkinArtMath.ShipSpriteHeight];
        System.Array.Copy(painted, 0, ship, 0, ship.Length);
        ChumnSkinArtSetup.AssignShip(skin, folder, ship);
        return true;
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
}
