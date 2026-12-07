using UnityEngine;

public static class ButtonFrameArt
{
    public const int Width = 360;
    public const int Height = 156;
    public const int SliceBorderX = 70;
    public const int SliceBorderY = 62;

    public const float Inset = 12f;
    public const float Chamfer = 30f;
    private const float GlowWidth = 5f;
    private const float NeonWidth = 7f;

    private struct Style
    {
        public Color32 Glow, Neon, Fill;
        public Style(Color32 glow, Color32 neon, Color32 fill) { Glow = glow; Neon = neon; Fill = fill; }
    }

    private static readonly Color32 Shadow = new Color32(0x06, 0x0D, 0x17, 255);

    private static Style For(string piece)
    {
        switch (piece)
        {
            case "btn_cyan": return new Style(Shadow, new Color32(0x7D, 0xB8, 0xD4, 255), new Color32(0x24, 0x5C, 0x7E, 255));
            case "btn_green": return new Style(Shadow, new Color32(0x74, 0xAE, 0x80, 255), new Color32(0x1F, 0x4A, 0x38, 255));
            case "btn_gold": return new Style(Shadow, new Color32(0xD9, 0xA2, 0x4A, 255), new Color32(0x4F, 0x3A, 0x16, 255));
            default: return new Style(Shadow, new Color32(0x4A, 0x86, 0xA6, 255), new Color32(0x13, 0x24, 0x3A, 255));
        }
    }

    public static Color32[] Paint(string piece)
    {
        Style style = For(piece);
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
                pixels[y * Width + x] = ColorAt(d, style);
            }
        }

        return pixels;
    }

    private static Color32 ColorAt(float d, Style style)
    {
        if (d > GlowWidth)
            return new Color32(0, 0, 0, 0);
        if (d > 0f)
            return new Color32(style.Glow.r, style.Glow.g, style.Glow.b, (byte)(Mathf.Round((1f - d / GlowWidth) * 3f) / 3f * 140f));
        if (d > -NeonWidth)
            return style.Neon;
        return style.Fill;
    }
}
