using UnityEngine;

public static class EllipseShape
{
    public static bool IsInside(Vector2 point, Vector2 center, Vector2 radii)
    {
        Vector2 d = point - center;
        return d.x * d.x / (radii.x * radii.x) + d.y * d.y / (radii.y * radii.y) <= 1f;
    }

    public static Sprite CreateRingSprite(int width, int height, float thickness, float innerAlpha)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float a = width * 0.5f - thickness;
        float b = height * 0.5f - thickness;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float px = x + 0.5f - width * 0.5f;
                float py = y + 0.5f - height * 0.5f;

                float f = px * px / (a * a) + py * py / (b * b) - 1f;
                Vector2 slope = new Vector2(2f * px / (a * a), 2f * py / (b * b));
                float distance = f / Mathf.Max(slope.magnitude, 0.0001f);

                float ring = Mathf.Clamp01(1f - Mathf.Abs(distance) / thickness);
                float inner = distance < 0f ? innerAlpha * Mathf.Clamp01(1f + distance / (b * 0.6f)) : 0f;

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(ring, inner)));
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }
}
