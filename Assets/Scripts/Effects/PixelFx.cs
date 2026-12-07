using UnityEngine;

public static class PixelFx
{
    public const float StepFps = 12f;

    public static float StepTime(float time, float fps)
    {
        if (fps <= 0f)
            return time;

        return Mathf.Floor(time * fps) / fps;
    }

    public static float QuantizeAlpha(float alpha, int steps)
    {
        float clamped = Mathf.Clamp01(alpha);
        if (steps <= 0)
            return clamped;

        return Mathf.Floor(clamped * steps + 0.0001f) / steps;
    }

    public static Vector2 SnapToCell(Vector2 position)
    {
        return new Vector2(
            Mathf.Round(position.x / PixelWorld.CellSize) * PixelWorld.CellSize,
            Mathf.Round(position.y / PixelWorld.CellSize) * PixelWorld.CellSize);
    }

    public static int CellsFor(float worldSize)
    {
        return Mathf.Max(1, Mathf.RoundToInt(worldSize / PixelWorld.CellSize));
    }

    private static readonly System.Collections.Generic.Dictionary<int, Sprite> SquareCache = new System.Collections.Generic.Dictionary<int, Sprite>();
    private static readonly System.Collections.Generic.Dictionary<int, Sprite> DiscCache = new System.Collections.Generic.Dictionary<int, Sprite>();

    public static Sprite CreateSprite(Color32[] texels, int width, int height, string name)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };

        texture.SetPixels32(texels);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 1f / PixelWorld.CellSize);
        sprite.name = name;
        return sprite;
    }

    public static Sprite Square(Color color)
    {
        Color32 c = color;
        int key = c.r << 24 | c.g << 16 | c.b << 8 | c.a;
        if (SquareCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        Sprite sprite = CreateSprite(new[] { c }, 1, 1, "PixelSquare");
        SquareCache[key] = sprite;
        return sprite;
    }

    public static Color32[] RasterizeDisc(int radiusCells, Color32 fill, Color32 rim)
    {
        int size = radiusCells * 2 + 1;
        var texels = new Color32[size * size];
        float outer = radiusCells + 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - radiusCells, dy = y - radiusCells;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > outer - 0.25f)
                    continue;

                texels[y * size + x] = d > outer - 1.25f ? rim : fill;
            }
        }

        return texels;
    }

    public static Sprite Disc(int radiusCells)
    {
        radiusCells = Mathf.Max(0, radiusCells);
        if (DiscCache.TryGetValue(radiusCells, out Sprite cached) && cached != null)
            return cached;

        int size = radiusCells * 2 + 1;
        Sprite sprite = CreateSprite(RasterizeDisc(radiusCells, new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 160)), size, size, "PixelDisc");
        DiscCache[radiusCells] = sprite;
        return sprite;
    }

    public static Color32[] RasterizeCrescent(int sizeCells, float angleDeg, int alphaSteps)
    {
        var texels = new Color32[sizeCells * sizeCells];
        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);

        for (int y = 0; y < sizeCells; y++)
        {
            for (int x = 0; x < sizeCells; x++)
            {
                float ux = (x + 0.5f) / sizeCells - 0.5f, uy = (y + 0.5f) / sizeCells - 0.5f;
                float px = ux * cos + uy * sin, py = -ux * sin + uy * cos;

                bool insideOuter = px * px + py * py <= 0.48f * 0.48f;
                float ix = px - 0.2f;
                bool outsideInner = ix * ix + py * py >= 0.42f * 0.42f;
                if (!insideOuter || !outsideInner)
                    continue;

                float tip = QuantizeAlpha(Mathf.Clamp01((0.25f - px) / 0.5f), alphaSteps);
                if (tip <= 0f)
                    continue;

                texels[y * sizeCells + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(tip * 255f));
            }
        }

        return texels;
    }
}
