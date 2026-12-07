using UnityEngine;

public static class UiFallbackSprites
{
    public static Texture2D CreateFrame(int width, int height, int border, int cornerRadius, Color borderColor, Color fillColor)
    {
        var tex = NewTexture(width, height);
        var pixels = new Color[width * height];
        Vector2 half = new Vector2(width, height) * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - half;
                float d = RoundedBoxDistance(p, half, cornerRadius);

                pixels[y * width + x] = d > 0f ? Color.clear
                    : d > -border ? borderColor
                    : fillColor;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    public const float VignetteInner = 0.85f;
    private const float VignetteRoundness = 4f;

    public static Texture2D CreateVignette(int size, Color color)
    {
        var tex = NewTexture(size, size);
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), VignetteRoundness) + Mathf.Pow(Mathf.Abs(v), VignetteRoundness), 1f / VignetteRoundness);
                float t = Mathf.Clamp01((d - VignetteInner) / (1f - VignetteInner));

                Color c = color;
                c.a = color.a * t * t * (3f - 2f * t);
                pixels[y * size + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D NewTexture(int width, int height)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
    }

    private static float RoundedBoxDistance(Vector2 p, Vector2 half, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(radius, radius);
        Vector2 outside = Vector2.Max(q, Vector2.zero);
        return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }
}
