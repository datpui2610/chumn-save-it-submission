using System.IO;
using UnityEditor;
using UnityEngine;

public static class ChumnShipArtSetup
{
    private const string SourcePath = "Assets/Art/Ship/SpaceShip_pixel.png";
    private const string TargetPath = "Assets/Art/Ship/SpaceShip.png";

    private const int CellSize = 4;
    private const int PaletteSize = 40;

    private const int OutputWidth = 2172;
    private const int OutputHeight = 724;
    private const int SpriteHeight = 687;

    private const int BodyTopRow = 400 / CellSize - 1;

    private const int MaxTextureSize = 4096;

    [MenuItem("Tools/Chumn Ship/Setup Pixel Ship")]
    private static void SetupPixelShip()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Ship] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        if (!File.Exists(SourcePath))
        {
            Debug.LogError("[Chumn Ship] Chưa có " + SourcePath + ". Tạo ảnh theo WORKING/ship-pixel-prompt_v01.md rồi chạy lại.");
            return;
        }

        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var output = new Texture2D(OutputWidth, OutputHeight, TextureFormat.RGBA32, false);
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(SourcePath)))
            {
                Debug.LogError("[Chumn Ship] Không đọc được " + SourcePath + ".");
                return;
            }

            Color32[] raw = source.GetPixels32();
            if (!IconSheetSlicer.HasTransparency(raw, 0))
            {
                Debug.LogError("[Chumn Ship] Ảnh không có nền trong suốt. Bảo ChatGPT làm lại với transparent background.");
                return;
            }

            PixelArtGrid.GridFit gridX = PixelArtGrid.FindGrid(PixelArtGrid.ColumnEdges(raw, source.width, source.height));
            PixelArtGrid.GridFit gridY = PixelArtGrid.FindGrid(PixelArtGrid.RowEdges(raw, source.width, source.height));

            Color32[] cells = PixelArtGrid.SampleCells(raw, source.width, source.height, gridX, gridY, out int columns, out int rows);
            cells = PixelArtGrid.ReducePalette(cells, PaletteSize);

            int bodyTop = PixelArtGrid.GetBodyTopRow(cells, columns, rows);
            if (bodyTop < 0)
            {
                Debug.LogError("[Chumn Ship] Ảnh trống, không có hình tàu.");
                return;
            }

            Color32[] painted = PixelArtGrid.PaintCells(cells, columns, rows, CellSize, OutputWidth, OutputHeight, 0, BodyTopRow - bodyTop);
            WarnIfCropped(cells, columns, rows, BodyTopRow - bodyTop);

            output.SetPixels32(painted);
            output.Apply();
            File.WriteAllBytes(TargetPath, output.EncodeToPNG());

            Debug.Log($"[Chumn Ship] Ô gốc {gridX.period:0.000} x {gridY.period:0.000} px, {columns} x {rows} ô. Mặt trên thân tàu từ hàng {bodyTop} → {BodyTopRow}.");
        }
        finally
        {
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(output);
        }

        AssetDatabase.ImportAsset(TargetPath, ImportAssetOptions.ForceUpdate);

        var importer = (TextureImporter)AssetImporter.GetAtPath(TargetPath);
        importer.maxTextureSize = MaxTextureSize;
        importer.SaveAndReimport();

        Debug.Log("[Chumn Ship] Đã ghi " + TargetPath + ".");
    }

    private static void WarnIfCropped(Color32[] cells, int columns, int rows, int shiftRows)
    {
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                if (cells[row * columns + column].a == 0)
                    continue;

                int bottom = (row + shiftRows) * CellSize;
                int left = column * CellSize;
                if (bottom < 0 || bottom + CellSize > SpriteHeight || left < 0 || left + CellSize > OutputWidth)
                {
                    Debug.LogWarning("[Chumn Ship] Tàu tràn khỏi khung sprite, phần ngoài khung sẽ bị cắt.");
                    return;
                }
            }
        }
    }
}
