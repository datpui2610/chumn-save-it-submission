using UnityEngine;

public static class PanelFrameArt
{
    public const int Width = 398;
    public const int Height = 354;
    public const int SliceBorder = 99;

    private const float Inset = 30f;
    private const float Chamfer = 44f;
    private const float GlowWidth = 6f;
    private const float NeonWidth = 7f;
    private const float GapWidth = 7f;
    private const float InnerWidth = 3f;

    private static readonly Color32 Glow = new Color32(0x06, 0x0D, 0x17, 255);
    private static readonly Color32 Neon = new Color32(0x5A, 0x9D, 0xBE, 255);
    private static readonly Color32 InnerLine = new Color32(0x23, 0x45, 0x60, 255);
    private static readonly Color32 Fill = new Color32(0x0F, 0x1D, 0x30, 255);

    public static Color32[] Paint()
    {
        var pixels = new Color32[Width * Height];
        float cx = (Width - 1) * 0.5f;
        float cy = (Height - 1) * 0.5f;
        float hw = cx - Inset;
        float hh = cy - Inset;

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float ax = Mathf.Abs(x - cx);
                float ay = Mathf.Abs(y - cy);
                float d = Mathf.Max(ax - hw, Mathf.Max(ay - hh, (ax + ay - (hw + hh - Chamfer)) * 0.7071f));
                pixels[y * Width + x] = ColorAt(d);
            }
        }

        return pixels;
    }

    private static Color32 ColorAt(float d)
    {
        if (d > GlowWidth)
            return new Color32(0, 0, 0, 0);
        if (d > 0f)
            return new Color32(Glow.r, Glow.g, Glow.b, (byte)(Mathf.Round((1f - d / GlowWidth) * 3f) / 3f * 150f));
        if (d > -NeonWidth)
            return Neon;
        if (d > -(NeonWidth + GapWidth))
            return Fill;
        if (d > -(NeonWidth + GapWidth + InnerWidth))
            return InnerLine;
        return Fill;
    }
}
