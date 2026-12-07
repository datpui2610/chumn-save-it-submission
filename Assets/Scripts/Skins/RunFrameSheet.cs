using UnityEngine;

public static class RunFrameSheet
{
    public static Color32[] RemoveSoftGlow(Color32[] pixels, byte alphaThreshold)
    {
        var result = new Color32[pixels.Length];

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            result[i] = p.a >= alphaThreshold
                ? new Color32(p.r, p.g, p.b, 255)
                : new Color32(0, 0, 0, 0);
        }

        return result;
    }

    public static RectInt GetOpaqueBounds(Color32[] pixels, int width, RectInt area, byte alphaThreshold)
    {
        int xMin = int.MaxValue;
        int yMin = int.MaxValue;
        int xMax = -1;
        int yMax = -1;

        for (int y = area.yMin; y < area.yMax; y++)
        {
            for (int x = area.xMin; x < area.xMax; x++)
            {
                if (pixels[y * width + x].a < alphaThreshold)
                    continue;

                xMin = Mathf.Min(xMin, x);
                yMin = Mathf.Min(yMin, y);
                xMax = Mathf.Max(xMax, x);
                yMax = Mathf.Max(yMax, y);
            }
        }

        return xMax < 0 ? new RectInt() : new RectInt(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
    }

    public static int GetHelmetCenterX(Color32[] pixels, int width, RectInt bounds, float topFraction, byte alphaThreshold)
    {
        int rows = Mathf.Max(1, Mathf.RoundToInt(bounds.height * topFraction));
        var top = new RectInt(bounds.xMin, bounds.yMax - rows, bounds.width, rows);
        RectInt helmet = GetOpaqueBounds(pixels, width, top, alphaThreshold);

        return helmet.xMin + (helmet.width - 1) / 2;
    }

    public static Color32[] CopyAligned(Color32[] pixels, int width, RectInt bounds, int helmetCenterX, int canvasWidth, int canvasHeight)
    {
        var canvas = new Color32[canvasWidth * canvasHeight];
        int offsetX = canvasWidth / 2 - helmetCenterX;

        for (int y = bounds.yMin; y < bounds.yMax; y++)
        {
            int canvasY = y - bounds.yMin;
            if (canvasY >= canvasHeight)
                break;

            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                int canvasX = x + offsetX;
                if (canvasX < 0 || canvasX >= canvasWidth)
                    continue;

                canvas[canvasY * canvasWidth + canvasX] = pixels[y * width + x];
            }
        }

        return canvas;
    }

    public static float GetPixelsPerUnit(int contentHeight, float worldHeight, float scale)
    {
        return contentHeight * scale / worldHeight;
    }

    public static int GetCanvasHeight(float pixelsPerUnit, float feetBelowPivot, float scale)
    {
        return RoundUpToMultipleOfFour(Mathf.CeilToInt(2f * feetBelowPivot * pixelsPerUnit / scale));
    }

    public static int RoundUpToMultipleOfFour(int value)
    {
        return (value + 3) / 4 * 4;
    }
}
