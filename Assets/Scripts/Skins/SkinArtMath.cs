using UnityEngine;

public enum SkinSheet
{
    Idle,
    Run,
    Attack,
}

public sealed class SkinFrames
{
    public Color32[][] frames;
    public int width;
    public int height;
    public float pixelsPerUnit;
    public Vector2 pivot;
}

public static class SkinArtMath
{
    public const float VisualScale = 2f;
    public const float WorldHeight = 2f;
    public const float FeetBelowPivot = 1f;
    public const float AttackReadyHeight = 1.9f;
    public const byte AlphaThreshold = 128;
    public const int MinComponentSize = 64;
    public const int ChumnPalette = 24;
    public const float HelmetTopFraction = 0.25f;
    public const float FeetBottomFraction = 0.2f;
    public const int SidePadding = 2;
    public const int LineGap = 4;
    public const byte LineAlphaThreshold = 24;

    public const int ShipCellSize = 4;
    public const int ShipPalette = 40;
    public const int ShipWidth = 2172;
    public const int ShipCanvasHeight = 724;
    public const int ShipSpriteHeight = 687;
    public const int ShipBodyTopRow = 400 / ShipCellSize - 1;
    public const float MinShipOverlap = 0.95f;

    public const string SkinArtRoot = "Assets/Art/Skins";
    public const string ShipFile = "ship.png";
    public const string ShipGameFile = "ship_game.png";
    public const string FramesFolder = "Frames";
    public const string AnimFolder = "Anim";

    public static string SkinFolder(string skinId)
    {
        return SkinArtRoot + "/" + skinId;
    }

    public static string GetSheetFile(SkinSheet kind)
    {
        switch (kind)
        {
            case SkinSheet.Run: return "run_sheet.png";
            case SkinSheet.Attack: return "attack_sheet.png";
            default: return "idle_sheet.png";
        }
    }

    public static bool HasCompleteArt(string folder, SkinTarget target)
    {
        if (target == SkinTarget.Ship)
            return System.IO.File.Exists(System.IO.Path.Combine(folder, ShipFile));

        foreach (SkinSheet kind in new[] { SkinSheet.Idle, SkinSheet.Run, SkinSheet.Attack })
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(folder, GetSheetFile(kind))))
                return false;
        }

        return true;
    }

    public static bool IsCodeSkin(string folder)
    {
        return System.IO.File.Exists(System.IO.Path.Combine(folder, CodeSkinPainter.MarkerFile));
    }

    public static bool HasArt(string folder, SkinTarget target)
    {
        return HasCompleteArt(folder, target) || IsCodeSkin(folder);
    }

    public static Vector2Int GetGrid(SkinSheet kind)
    {
        return kind == SkinSheet.Run ? new Vector2Int(3, 2) : new Vector2Int(4, 1);
    }

    public static int[] GetUsedCells(SkinSheet kind)
    {
        return kind == SkinSheet.Run ? new[] { 0, 1, 3, 5 } : new[] { 0, 1, 2, 3 };
    }

    public static SkinFrames BuildFrames(Color32[] sheet, int width, int height, SkinSheet kind)
    {
        var cleaned = (Color32[])sheet.Clone();
        RemoveThinLines(cleaned, width, height, Mathf.Max(8, height / 6), LineGap);
        Color32[] pixels = RunFrameSheet.RemoveSoftGlow(cleaned, AlphaThreshold);

        Vector2Int grid = GetGrid(kind);
        RectInt[] cells = IconSheetSlicer.SliceGrid(pixels, width, height, grid.x, grid.y, AlphaThreshold, MinComponentSize);
        int[] used = GetUsedCells(kind);

        var bounds = new RectInt[used.Length];
        var anchorX = new int[used.Length];
        int maxHeight = 0;
        int halfWidth = 0;

        for (int i = 0; i < used.Length; i++)
        {
            bounds[i] = cells[used[i]];
            if (bounds[i].width == 0 || bounds[i].height == 0)
                return null;

            anchorX[i] = kind == SkinSheet.Attack
                ? GetBottomCenterX(pixels, width, bounds[i], FeetBottomFraction)
                : RunFrameSheet.GetHelmetCenterX(pixels, width, bounds[i], HelmetTopFraction, AlphaThreshold);

            maxHeight = Mathf.Max(maxHeight, bounds[i].height);
            halfWidth = Mathf.Max(halfWidth, Mathf.Max(anchorX[i] - bounds[i].xMin + 1, bounds[i].xMax - anchorX[i]));
        }

        int reference = kind == SkinSheet.Attack ? bounds[0].height : maxHeight;
        float targetHeight = kind == SkinSheet.Attack ? AttackReadyHeight : WorldHeight;
        float pixelsPerUnit = RunFrameSheet.GetPixelsPerUnit(reference, targetHeight, VisualScale);

        float feetPixels = FeetBelowPivot * pixelsPerUnit / VisualScale;
        int canvasWidth = RunFrameSheet.RoundUpToMultipleOfFour((halfWidth + SidePadding) * 2);
        int canvasHeight = RunFrameSheet.RoundUpToMultipleOfFour(Mathf.Max(maxHeight, Mathf.CeilToInt(2f * feetPixels)));
        int cell = PixelWorld.GetTexelsPerCell(pixelsPerUnit, VisualScale);

        var frames = new Color32[used.Length][];
        for (int i = 0; i < used.Length; i++)
        {
            frames[i] = RunFrameSheet.CopyAligned(pixels, width, bounds[i], anchorX[i], canvasWidth, canvasHeight);
            PixelArtGrid.PixelateRect(frames[i], canvasWidth, canvasHeight, new RectInt(0, 0, canvasWidth, canvasHeight), cell, cell, ChumnPalette);
        }

        return new SkinFrames
        {
            frames = frames,
            width = canvasWidth,
            height = canvasHeight,
            pixelsPerUnit = pixelsPerUnit,
            pivot = new Vector2(0.5f, feetPixels / canvasHeight),
        };
    }

    public static void RemoveThinLines(Color32[] pixels, int width, int height, int minLength, int gap)
    {
        var erase = new bool[pixels.Length];

        for (int x = 0; x < width; x++)
            MarkThinRuns(pixels, width, height, x, true, minLength, gap, erase);
        for (int y = 0; y < height; y++)
            MarkThinRuns(pixels, width, height, y, false, minLength, gap, erase);

        for (int i = 0; i < pixels.Length; i++)
        {
            if (erase[i])
                pixels[i] = new Color32(0, 0, 0, 0);
        }
    }

    private static void MarkThinRuns(Color32[] pixels, int width, int height, int line, bool vertical, int minLength, int gap, bool[] erase)
    {
        int length = vertical ? height : width;
        int start = -1;

        for (int t = 0; t <= length; t++)
        {
            bool opaque = t < length && pixels[Index(width, line, t, vertical)].a >= LineAlphaThreshold;
            if (opaque && start < 0)
            {
                start = t;
                continue;
            }

            if (opaque || start < 0)
                continue;

            int run = t - start;
            if (run >= minLength && SidesMostlyEmpty(pixels, width, height, line, start, t, vertical, gap))
            {
                for (int s = start; s < t; s++)
                    erase[Index(width, line, s, vertical)] = true;
            }

            start = -1;
        }
    }

    private static bool SidesMostlyEmpty(Color32[] pixels, int width, int height, int line, int from, int to, bool vertical, int gap)
    {
        int across = vertical ? width : height;
        int filled = 0;
        int total = 0;

        foreach (int side in new[] { line - gap, line + gap })
        {
            if (side < 0 || side >= across)
                continue;

            for (int t = from; t < to; t++)
            {
                total++;
                if (pixels[Index(width, side, t, vertical)].a >= LineAlphaThreshold)
                    filled++;
            }
        }

        return total > 0 && filled <= total / 5;
    }

    private static int Index(int width, int line, int t, bool vertical)
    {
        return vertical ? t * width + line : line * width + t;
    }

    public static int GetBottomCenterX(Color32[] pixels, int width, RectInt bounds, float bottomFraction)
    {
        int rows = Mathf.Max(1, Mathf.RoundToInt(bounds.height * bottomFraction));
        RectInt feet = RunFrameSheet.GetOpaqueBounds(pixels, width, new RectInt(bounds.xMin, bounds.yMin, bounds.width, rows), AlphaThreshold);
        return feet.width == 0 ? bounds.xMin + bounds.width / 2 : feet.xMin + (feet.width - 1) / 2;
    }

    public static Color32[] BuildShip(Color32[] raw, int width, int height, Color32[] defaultShip, out float overlap)
    {
        overlap = 0f;

        PixelArtGrid.GridFit gridX = PixelArtGrid.FindGrid(PixelArtGrid.ColumnEdges(raw, width, height));
        PixelArtGrid.GridFit gridY = PixelArtGrid.FindGrid(PixelArtGrid.RowEdges(raw, width, height));
        Color32[] cells = PixelArtGrid.SampleCells(raw, width, height, gridX, gridY, out int columns, out int rows);
        cells = PixelArtGrid.ReducePalette(cells, ShipPalette);

        int bodyTop = PixelArtGrid.GetBodyTopRow(cells, columns, rows);
        int skinLeft = LeftmostOpaqueColumn(cells, columns, rows);
        int defaultLeft = LeftmostOpaqueColumn(defaultShip, ShipWidth, ShipSpriteHeight);
        if (bodyTop < 0 || skinLeft < 0 || defaultLeft < 0)
            return null;

        int shiftColumns = defaultLeft / ShipCellSize - skinLeft;
        Color32[] painted = PixelArtGrid.PaintCells(cells, columns, rows, ShipCellSize, ShipWidth, ShipCanvasHeight, shiftColumns, ShipBodyTopRow - bodyTop);

        var ship = new Color32[ShipWidth * ShipSpriteHeight];
        System.Array.Copy(painted, 0, ship, 0, ship.Length);
        overlap = SilhouetteOverlap(ship, defaultShip, AlphaThreshold);
        return ship;
    }

    private static int LeftmostOpaqueColumn(Color32[] pixels, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (pixels[y * width + x].a >= AlphaThreshold)
                    return x;
            }
        }

        return -1;
    }

    public static float SilhouetteOverlap(Color32[] a, Color32[] b, byte alphaThreshold)
    {
        if (a == null || b == null || a.Length != b.Length)
            return 0f;

        int both = 0;
        int either = 0;
        for (int i = 0; i < a.Length; i++)
        {
            bool inA = a[i].a >= alphaThreshold;
            bool inB = b[i].a >= alphaThreshold;
            if (inA && inB) both++;
            if (inA || inB) either++;
        }

        return either == 0 ? 0f : (float)both / either;
    }
}
