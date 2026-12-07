using UnityEngine;

public static class UiKitSpec
{
    public const int Columns = 4;
    public const int Rows = 3;

    public static readonly string[] PieceNames =
    {
        "panel", "card", "slot", "pill",
        "btn_cyan", "btn_gold", "btn_green", "btn_dark",
        "bar", "btn_close", "btn_pause", "divider"
    };

    public const float BarLineCenterRatio = 0.2f;
    public const float BarPlateRatio = 0.73f;

    public const float OpaqueAlpha = 0.94f;

    public static float SnapAlpha(float alpha)
    {
        return alpha >= OpaqueAlpha ? 1f : alpha;
    }

    public static bool IsSliced(string piece)
    {
        return piece != "btn_close" && piece != "btn_pause";
    }

    public static Vector2 GetBarInset(float spriteHeight, float pixelsPerUnitMultiplier)
    {
        return new Vector2(
            spriteHeight * BarPlateRatio / pixelsPerUnitMultiplier,
            spriteHeight * BarLineCenterRatio / pixelsPerUnitMultiplier);
    }

    public static Vector4 GetBorder(string piece, int width, int height)
    {
        if (!IsSliced(piece))
            return Vector4.zero;

        float side;
        float cap;
        int shortSide = Mathf.Min(width, height);

        switch (piece)
        {
            case "panel": side = cap = Mathf.Round(shortSide * 0.28f); break;
            case "card": side = cap = Mathf.Round(shortSide * 0.22f); break;
            case "slot": side = cap = Mathf.Round(shortSide * 0.30f); break;
            case "pill": side = Mathf.Round(height * 0.5f); cap = Mathf.Round(height * 0.45f); break;
            case "bar": side = Mathf.Min(Mathf.Round(height * 1.2f), Mathf.Floor(width / 3f)); cap = Mathf.Round(height * 0.4f); break;
            case "divider": side = Mathf.Round(width * 0.15f); cap = 0f; break;
            default: side = Mathf.Round(height * 0.45f); cap = Mathf.Round(height * 0.40f); break;
        }

        side = Mathf.Min(side, Mathf.Floor((width - 1) / 2f));
        cap = Mathf.Min(cap, Mathf.Floor((height - 1) / 2f));

        return new Vector4(side, cap, side, cap);
    }
}
