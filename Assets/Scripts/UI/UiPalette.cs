using UnityEngine;

public static class UiPalette
{
    public static readonly Color PanelFill = new Color(0x0F / 255f, 0x1D / 255f, 0x30 / 255f, 0.92f);
    public static readonly Color Backdrop = new Color(0f, 0f, 0f, 0.7f);
    public static readonly Color ShopBackdrop = new Color(0f, 0f, 0f, 0.85f);
    public static readonly Color Neon = Hex(0x7F, 0xC1, 0xDC);
    public static readonly Color NeonDeep = Hex(0x2B, 0x5F, 0x82);
    public static readonly Color Text = Hex(0xE6, 0xFA, 0xFF);
    public static readonly Color TextMuted = Hex(0x9F, 0xB6, 0xD9);
    public static readonly Color Gold = Hex(0xFF, 0xD9, 0x66);
    public static readonly Color Go = Hex(0x3F, 0xBF, 0x6A);
    public static readonly Color Close = Hex(0xD4, 0x74, 0x5C);
    public static readonly Color Danger = Hex(0xFF, 0x4D, 0x6A);
    public static readonly Color TextOutline = Hex(0x05, 0x0A, 0x1F);

    public const float DisplaySize = 96f;
    public const float TitleSize = 56f;
    public const float ButtonSize = 36f;
    public const float BodySize = 28f;
    public const float CaptionSize = 22f;
    public const float OutlineWidth = 0.2f;

    private static Color Hex(byte r, byte g, byte b)
    {
        return new Color32(r, g, b, 0xFF);
    }
}
