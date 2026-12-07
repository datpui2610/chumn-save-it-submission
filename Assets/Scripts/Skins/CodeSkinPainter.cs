using System.Collections.Generic;
using UnityEngine;

public enum CodeSkin
{
    None,
    Ninja,
    Knight,
    Robot,
    Military,
    Future,
    Royal,
}

public static class CodeSkinPainter
{
    public const int Empty = 0;
    public const int Outline = 1;
    public const int Energy = 2;
    public const int Accent = 3;
    public const int Suit = 4;
    public const int Visor = 5;

    public const string MarkerFile = "code_skin.txt";

    private const float NeckFraction = 0.5f;
    private const int MaxVisorCells = 45;
    private const int FuselageDepth = 43;
    private const float MilitaryGain = 1.0f;
    private const float CamoLift = 0.12f;
    private const float FutureGain = 1.2f;
    private const float RoyalGain = 1.35f;
    private const float StripeBlend = 0.6f;

    private static readonly Vector2Int[] Neighbours = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

    public static CodeSkin ForSkinId(string skinId)
    {
        switch (skinId)
        {
            case "chumn_ember": return CodeSkin.Ninja;
            case "chumn_mint": return CodeSkin.Knight;
            case "chumn_violet": return CodeSkin.Robot;
            case "ship_ember": return CodeSkin.Military;
            case "ship_ocean": return CodeSkin.Future;
            case "ship_gold": return CodeSkin.Royal;
            default: return CodeSkin.None;
        }
    }

    public static Color32[] ToCells(Color32[] pixels, int width, int height, int cell, out int columns, out int rows)
    {
        columns = (width + cell - 1) / cell;
        rows = (height + cell - 1) / cell;
        var cells = new Color32[columns * rows];
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                int px = Mathf.Min(x * cell + cell / 2, width - 1);
                int py = Mathf.Min(y * cell + cell / 2, height - 1);
                cells[y * columns + x] = pixels[py * width + px];
            }
        }

        return cells;
    }

    public static Color32[] FromCells(Color32[] cells, int columns, int rows, int cell, int width, int height)
    {
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int cx = Mathf.Min(x / cell, columns - 1), cy = Mathf.Min(y / cell, rows - 1);
                pixels[y * width + x] = cells[cy * columns + cx];
            }
        }

        return pixels;
    }

    public static int Classify(Color32 c, out float value)
    {
        Color.RGBToHSV(c, out float h, out float s, out value);
        if (c.a == 0) return Empty;
        if (value < 0.2f) return Outline;
        if (h > 0.48f && h < 0.72f && s > 0.55f && value > 0.4f) return Energy;
        if ((h < 0.13f || h > 0.92f) && s > 0.45f) return Accent;
        return Suit;
    }

    public static int[] ClassifyFrame(Color32[] cells, int width, int height, out float[] values)
    {
        var kinds = new int[cells.Length];
        values = new float[cells.Length];
        for (int i = 0; i < cells.Length; i++)
            kinds[i] = Classify(cells[i], out values[i]);

        GetHead(kinds, width, height, out int neck, out int headLeft, out int headRight, out _, out _);

        foreach (List<int> component in Components(kinds, width, height, Energy))
        {
            bool inHead = component.Count <= MaxVisorCells && component.TrueForAll(i => i / width >= neck - 1 && i % width >= headLeft - 1 && i % width <= headRight + 1);
            if (inHead)
                foreach (int i in component) kinds[i] = Visor;
        }

        for (int pass = 0; pass < 2; pass++)
        {
            var grow = new List<int>();
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i] != Suit || !IsWhite(cells[i]))
                    continue;

                int x = i % width, y = i / width;
                foreach (Vector2Int d in Neighbours)
                {
                    int nx = x + d.x, ny = y + d.y;
                    if (nx >= 0 && ny >= 0 && nx < width && ny < height && kinds[ny * width + nx] == Energy)
                    {
                        grow.Add(i);
                        break;
                    }
                }
            }

            foreach (int i in grow) kinds[i] = Energy;
        }

        return kinds;
    }

    public static Color32[] PaintChumn(Color32[] cells, int width, int height, CodeSkin skin)
    {
        int[] kinds = ClassifyFrame(cells, width, height, out float[] values);
        GetHead(kinds, width, height, out _, out int headLeft, out int headRight, out int top, out int bottom);

        var result = new Color32[cells.Length];
        for (int i = 0; i < cells.Length; i++)
            result[i] = kinds[i] == Empty ? new Color32(0, 0, 0, 0) : ChumnColor(skin, kinds[i], values[i]);

        PaintVisorSlit(result, kinds, width, height, skin);

        if (skin == CodeSkin.Ninja)
            PaintScarf(result, kinds, width, height, top, bottom);

        if (skin == CodeSkin.Knight)
        {
            int mid = (headLeft + headRight) / 2;
            for (int y = top - 1; y <= top; y++)
                for (int x = mid - 2; x <= mid + 1; x++)
                    if (x >= 0 && x < width && y >= 0 && kinds[y * width + x] == Suit)
                        result[y * width + x] = y == top ? C(66, 66, 76) : C(32, 32, 40);
        }

        if (skin == CodeSkin.Robot && top >= 0)
        {
            int neck = bottom + (int)((top - bottom) * NeckFraction);
            int waist = bottom + (int)((top - bottom) * 0.3f);
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i] != Suit) continue;
                int y = i / width;
                bool torso = y >= waist && y < neck;
                result[i] = torso ? Ramp(C(120, 14, 20), C(240, 56, 48), values[i]) : Ramp(C(150, 56, 8), C(255, 150, 40), values[i]);
            }
        }

        return result;
    }

    private static Color32 ChumnColor(CodeSkin skin, int kind, float v)
    {
        if (kind == Outline) return C(18, 16, 22);

        switch (skin)
        {
            case CodeSkin.Ninja:
                if (kind == Energy) return Ramp(C(170, 20, 30), C(255, 150, 140), v);
                if (kind == Accent) return Ramp(C(120, 14, 26), C(236, 44, 52), v);
                if (kind == Visor) return C(26, 26, 34);
                return Ramp(C(30, 30, 40), C(96, 96, 116), v * v);
            case CodeSkin.Knight:
                if (kind == Energy) return Ramp(C(150, 160, 175), C(250, 252, 255), v);
                if (kind == Accent) return Ramp(C(24, 24, 30), C(74, 76, 86), v);
                if (kind == Visor) return C(20, 22, 30);
                return Ramp(C(64, 72, 92), C(226, 232, 244), v * v);
            default:
                if (kind == Energy) return Ramp(C(230, 110, 20), C(255, 225, 130), v);
                if (kind == Accent) return Ramp(C(96, 102, 114), C(200, 206, 216), v);
                if (kind == Visor) return Ramp(C(255, 170, 40), C(255, 240, 170), v);
                return Ramp(C(150, 56, 8), C(255, 150, 40), v);
        }
    }

    private static void PaintVisorSlit(Color32[] result, int[] kinds, int width, int height, CodeSkin skin)
    {
        if (skin == CodeSkin.Robot)
            return;

        int y0 = height, y1 = -1, x0 = width;
        for (int i = 0; i < kinds.Length; i++)
        {
            if (kinds[i] != Visor) continue;
            y0 = Mathf.Min(y0, i / width);
            y1 = Mathf.Max(y1, i / width);
            x0 = Mathf.Min(x0, i % width);
        }

        if (y1 < 0)
            return;

        int slit = (y0 + y1) / 2;
        for (int i = 0; i < kinds.Length; i++)
        {
            if (kinds[i] == Visor && i / width == slit && i % width > x0)
                result[i] = skin == CodeSkin.Ninja ? C(255, 60, 60) : C(180, 190, 205);
        }
    }

    private static void PaintScarf(Color32[] result, int[] kinds, int width, int height, int top, int bottom)
    {
        if (top < 0)
            return;

        int neck = bottom + (int)((top - bottom) * 0.55f);
        int left = width;
        for (int x = 0; x < width; x++)
        {
            if (kinds[neck * width + x] != Empty)
            {
                left = x;
                break;
            }
        }

        for (int i = 1; i <= 4; i++)
        {
            int x = left - i;
            if (x < 0) break;

            int y = neck - (i >= 3 ? 1 : 0);
            if (y >= 0 && kinds[y * width + x] == Empty)
                result[y * width + x] = i == 4 ? C(18, 16, 22) : C(220, 40, 48);

            if (i <= 3 && y - 1 >= 0 && kinds[(y - 1) * width + x] == Empty)
                result[(y - 1) * width + x] = i == 3 ? C(18, 16, 22) : C(150, 20, 30);
        }
    }

    private static void GetHead(int[] kinds, int width, int height, out int neck, out int headLeft, out int headRight, out int top, out int bottom)
    {
        top = -1;
        bottom = -1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int k = kinds[y * width + x];
                if (k != Outline && k != Accent && k != Suit) continue;
                if (bottom < 0) bottom = y;
                top = y;
            }
        }

        neck = bottom + (int)((top - bottom) * NeckFraction);
        headLeft = width;
        headRight = -1;
        for (int y = Mathf.Max(0, neck); y <= top; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int k = kinds[y * width + x];
                if (k != Outline && k != Suit) continue;
                headLeft = Mathf.Min(headLeft, x);
                headRight = Mathf.Max(headRight, x);
            }
        }
    }

    private static List<List<int>> Components(int[] kinds, int width, int height, int kind)
    {
        var result = new List<List<int>>();
        var seen = new bool[kinds.Length];
        var queue = new Queue<int>();

        for (int start = 0; start < kinds.Length; start++)
        {
            if (kinds[start] != kind || seen[start]) continue;

            var component = new List<int>();
            seen[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                component.Add(i);
                int x = i % width, y = i / width;
                foreach (Vector2Int d in Neighbours)
                {
                    int nx = x + d.x, ny = y + d.y;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int j = ny * width + nx;
                    if (seen[j] || kinds[j] != kind) continue;
                    seen[j] = true;
                    queue.Enqueue(j);
                }
            }

            result.Add(component);
        }

        return result;
    }

    private static bool IsWhite(Color32 c)
    {
        Color.RGBToHSV(c, out _, out float s, out float v);
        return v > 0.85f && s < 0.3f;
    }

    public static Color32[] PaintShip(Color32[] cells, int width, int height, CodeSkin skin)
    {
        int bodyTop = PixelArtGrid.GetBodyTopRow(cells, width, height);
        int left = width, right = -1;
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i].a == 0) continue;
            left = Mathf.Min(left, i % width);
            right = Mathf.Max(right, i % width);
        }

        var result = new Color32[cells.Length];
        if (bodyTop < 0 || right < 0)
            return result;

        int fuselageBottom = bodyTop - FuselageDepth;
        int mid = (bodyTop + fuselageBottom) / 2;
        int tailX = right - (right - left) / 7;
        bool Fuselage(int x, int y) => y <= bodyTop && y >= fuselageBottom && x > left + 30 && x < tailX;

        for (int i = 0; i < cells.Length; i++)
        {
            Color32 c = cells[i];
            if (c.a == 0) continue;

            Color.RGBToHSV(c, out float h, out float s, out float v);
            bool outline = v < 0.16f;
            bool window = h > 0.5f && h < 0.7f && s > 0.62f && v > 0.45f;
            bool light = (h < 0.12f || h > 0.95f) && s > 0.5f && v > 0.5f;
            if (outline || light)
            {
                result[i] = c;
                continue;
            }

            int x = i % width, y = i / width;
            switch (skin)
            {
                case CodeSkin.Military:
                    if (window) { result[i] = Ramp(C(16, 40, 24), C(70, 130, 80), v); break; }
                    float n = Noise(x / 11f, y / 7f) * 0.7f + Noise(x / 4f + 50f, y / 4f) * 0.3f;
                    float bright = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.68f, n));
                    float dark = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.44f, 0.30f, n));
                    Color32 camo = Color32.Lerp(Color32.Lerp(C(64, 118, 50), C(118, 160, 78), bright), C(30, 74, 36), dark);
                    result[i] = Shade(camo, v, MilitaryGain + CamoLift * (bright - dark));
                    break;
                case CodeSkin.Future:
                    if (window) { result[i] = Ramp(C(120, 220, 255), C(230, 252, 255), v); break; }
                    result[i] = Shade(x > tailX && y > bodyTop + 1 ? C(30, 150, 200) : C(24, 120, 190), v, FutureGain);
                    if (Fuselage(x, y) && (y == mid + 5 || y == mid - 1))
                        result[i] = Color32.Lerp(result[i], C(200, 246, 255), StripeBlend);
                    break;
                default:
                    if (window) { result[i] = Ramp(C(80, 46, 6), C(170, 110, 20), v); break; }
                    result[i] = Shade(C(230, 170, 40), v, RoyalGain);
                    if (Fuselage(x, y) && y == mid)
                        result[i] = Color32.Lerp(result[i], C(255, 236, 150), StripeBlend);
                    break;
            }
        }

        if (skin == CodeSkin.Military)
        {
            StampStar(result, width, height, left + (int)((right - left) * 0.42f), mid + 6, 9f);
            StampStar(result, width, height, tailX + 14, bodyTop + 18, 7f);
        }
        else if (skin == CodeSkin.Royal)
        {
            StampCrown(result, width, height, tailX + 14, bodyTop + 16);
        }

        return result;
    }

    private static void StampStar(Color32[] cells, int width, int height, int cx, int cy, float radius)
    {
        float segment = 2f * Mathf.PI / 5f;
        for (int y = cy - (int)radius - 1; y <= cy + radius + 1; y++)
        {
            for (int x = cx - (int)radius - 1; x <= cx + radius + 1; x++)
            {
                if (x < 0 || y < 0 || x >= width || y >= height || cells[y * width + x].a == 0) continue;

                float dx = x - cx, dy = y - cy;
                float angle = Mathf.Atan2(dy, dx) - Mathf.PI / 2f;
                float k = Mathf.Repeat(angle + segment / 2f, segment) / segment;
                float edge = Mathf.Lerp(radius * 0.42f, radius, 1f - Mathf.Abs(k - 0.5f) * 2f);
                if (Mathf.Sqrt(dx * dx + dy * dy) <= edge)
                    cells[y * width + x] = C(238, 238, 228);
            }
        }
    }

    private static void StampCrown(Color32[] cells, int width, int height, int cx, int cy)
    {
        string[] crown = { "X.X.X", "XXXXX", "XXXXX", "XXXXX" };
        for (int r = 0; r < crown.Length; r++)
        {
            for (int c = 0; c < crown[r].Length; c++)
            {
                if (crown[r][c] != 'X') continue;
                for (int yy = 0; yy < 3; yy++)
                {
                    for (int xx = 0; xx < 3; xx++)
                    {
                        int x = cx - 7 + c * 3 + xx, y = cy + 6 - r * 3 + yy;
                        if (x < 0 || y < 0 || x >= width || y >= height || cells[y * width + x].a == 0) continue;
                        bool rim = xx == 0 || yy == 0;
                        cells[y * width + x] = rim ? C(130, 84, 10) : r == 0 ? C(255, 245, 170) : C(250, 200, 60);
                    }
                }
            }
        }
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }
    }

    private static float Noise(float x, float y)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0), Hash(x0 + 1, y0), fx), Mathf.Lerp(Hash(x0, y0 + 1), Hash(x0 + 1, y0 + 1), fx), fy);
    }

    private static Color32 C(int r, int g, int b)
    {
        return new Color32((byte)r, (byte)g, (byte)b, 255);
    }

    private static Color32 Ramp(Color32 dark, Color32 light, float t)
    {
        return Color32.Lerp(dark, light, Mathf.Clamp01(t));
    }

    private static Color32 Shade(Color32 tone, float baseValue, float gain)
    {
        Color.RGBToHSV(tone, out float h, out float s, out _);
        Color rgb = Color.HSVToRGB(h, s, Mathf.Clamp01(baseValue * gain));
        return new Color32((byte)Mathf.RoundToInt(rgb.r * 255f), (byte)Mathf.RoundToInt(rgb.g * 255f), (byte)Mathf.RoundToInt(rgb.b * 255f), 255);
    }

    private static Color32 Mul(Color32 c, float f)
    {
        return new Color32((byte)Mathf.Clamp(c.r * f, 0f, 255f), (byte)Mathf.Clamp(c.g * f, 0f, 255f), (byte)Mathf.Clamp(c.b * f, 0f, 255f), 255);
    }
}
