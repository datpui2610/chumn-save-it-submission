using UnityEngine;

public static class UiTone
{
    private static readonly float[] Stops = { 0f, 0.13f, 0.3f, 0.5f, 0.75f, 0.9f, 1f };

    private static readonly Color32[] Blue =
    {
        new Color32(0x0A, 0x14, 0x20, 0xFF), new Color32(0x0F, 0x1D, 0x30, 0xFF), new Color32(0x1B, 0x38, 0x52, 0xFF),
        new Color32(0x2F, 0x66, 0x88, 0xFF), new Color32(0x5A, 0x9D, 0xBE, 0xFF), new Color32(0xA9, 0xCF, 0xDD, 0xFF),
        new Color32(0xF2, 0xE6, 0xCF, 0xFF)
    };

    private static readonly Color32[] Brick =
    {
        new Color32(0x0F, 0x12, 0x1C, 0xFF), new Color32(0x1C, 0x17, 0x20, 0xFF), new Color32(0x6E, 0x35, 0x30, 0xFF),
        new Color32(0xB2, 0x54, 0x42, 0xFF), new Color32(0xD4, 0x74, 0x5C, 0xFF), new Color32(0xE8, 0xB0, 0x98, 0xFF),
        new Color32(0xF2, 0xE6, 0xCF, 0xFF)
    };

    public static bool ShouldMute(string piece)
    {
        return piece == "bar" || piece == "btn_close" || piece == "btn_pause" || piece == "card"
            || piece == "divider" || piece == "pill" || piece == "slot";
    }

    public static Color Mute(Color c)
    {
        float light = c.r * 0.25f + c.g * 0.5f + c.b * 0.25f;
        bool pink = c.r > c.g + 0.15f;
        Color32[] ramp = pink ? Brick : Blue;

        int i = 1;
        while (i < Stops.Length - 1 && light > Stops[i])
            i++;

        Color result = Color.Lerp(ramp[i - 1], ramp[i], Mathf.InverseLerp(Stops[i - 1], Stops[i], light));
        result.a = c.a >= UiKitSpec.OpaqueAlpha ? c.a : c.a * 0.35f;
        return result;
    }
}
