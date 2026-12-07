using UnityEngine;

public static class ButtonArt
{
    public static void EraseWithColumn(Color32[] pixels, int width, int xMin, int xMax, int yMin, int yMax, int sourceX)
    {
        if (pixels == null || width <= 0)
            return;

        int height = pixels.Length / width;
        xMin = Mathf.Max(0, xMin);
        xMax = Mathf.Min(width - 1, xMax);
        yMin = Mathf.Max(0, yMin);
        yMax = Mathf.Min(height - 1, yMax);
        sourceX = Mathf.Clamp(sourceX, 0, width - 1);

        for (int y = yMin; y <= yMax; y++)
        {
            Color32 source = pixels[y * width + sourceX];
            for (int x = xMin; x <= xMax; x++)
                pixels[y * width + x] = source;
        }
    }

    public static (int left, int right) GetOpaqueSpanX(Color32[] pixels, int width, byte minAlpha)
    {
        if (pixels == null || width <= 0)
            return (0, Mathf.Max(0, width - 1));

        int left = width, right = -1;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a < minAlpha)
                continue;

            int x = i % width;
            if (x < left) left = x;
            if (x > right) right = x;
        }

        return right < 0 ? (0, width - 1) : (left, right);
    }

    public static void MirrorRightOntoLeft(Color32[] pixels, int width, int xTo, int axisSum, int yMin, int yMax)
    {
        if (pixels == null || width <= 0)
            return;

        int height = pixels.Length / width;
        xTo = Mathf.Min(xTo, width - 1);
        for (int y = Mathf.Max(0, yMin); y <= Mathf.Min(height - 1, yMax); y++)
            for (int x = 0; x <= xTo; x++)
            {
                int source = axisSum - x;
                if (source > xTo && source < width)
                    pixels[y * width + x] = pixels[y * width + source];
            }
    }

    public static Color32[] FitInto(Color32[] art, int artWidth, RectInt artBounds, int canvasWidth, int canvasHeight, RectInt target)
    {
        var canvas = new Color32[canvasWidth * canvasHeight];
        if (art == null || artWidth <= 0 || artBounds.width <= 0 || artBounds.height <= 0 || target.width <= 0 || target.height <= 0)
            return canvas;

        int artHeight = art.Length / artWidth;
        int yStart = Mathf.Max(0, target.yMin), yEnd = Mathf.Min(canvasHeight, target.yMax);
        int xStart = Mathf.Max(0, target.xMin), xEnd = Mathf.Min(canvasWidth, target.xMax);

        for (int y = yStart; y < yEnd; y++)
        {
            float sourceY = artBounds.yMin + (y - target.yMin + 0.5f) / target.height * artBounds.height - 0.5f;
            for (int x = xStart; x < xEnd; x++)
            {
                float sourceX = artBounds.xMin + (x - target.xMin + 0.5f) / target.width * artBounds.width - 0.5f;
                canvas[y * canvasWidth + x] = SampleBilinear(art, artWidth, artHeight, sourceX, sourceY, artBounds);
            }
        }

        return canvas;
    }

    private static Color32 SampleBilinear(Color32[] pixels, int width, int height, float x, float y, RectInt area)
    {
        x = Mathf.Clamp(x, area.xMin, Mathf.Min(area.xMax, width) - 1);
        y = Mathf.Clamp(y, area.yMin, Mathf.Min(area.yMax, height) - 1);

        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        int x1 = Mathf.Min(x0 + 1, Mathf.Min(area.xMax, width) - 1);
        int y1 = Mathf.Min(y0 + 1, Mathf.Min(area.yMax, height) - 1);
        float fx = x - x0, fy = y - y0;

        float r = 0f, g = 0f, b = 0f, a = 0f;
        void Add(int px, int py, float weight)
        {
            Color32 c = pixels[py * width + px];
            float alpha = c.a * weight;
            r += c.r * alpha;
            g += c.g * alpha;
            b += c.b * alpha;
            a += alpha;
        }

        Add(x0, y0, (1f - fx) * (1f - fy));
        Add(x1, y0, fx * (1f - fy));
        Add(x0, y1, (1f - fx) * fy);
        Add(x1, y1, fx * fy);

        if (a <= 0f)
            return new Color32(0, 0, 0, 0);

        return new Color32(
            (byte)Mathf.Clamp(Mathf.RoundToInt(r / a), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(g / a), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(b / a), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(a), 0, 255));
    }

    public static void EraseWithRowBlend(Color32[] pixels, int width, int xMin, int xMax, int yMin, int yMax)
    {
        if (pixels == null || width <= 0)
            return;

        int height = pixels.Length / width;
        xMin = Mathf.Max(0, xMin);
        xMax = Mathf.Min(width - 1, xMax);
        yMin = Mathf.Max(0, yMin);
        yMax = Mathf.Min(height - 1, yMax);
        if (xMin > xMax)
            return;

        int left = xMin - 1, right = xMax + 1;
        bool hasLeft = left >= 0, hasRight = right < width;
        if (!hasLeft && !hasRight)
            return;

        for (int y = yMin; y <= yMax; y++)
        {
            Color32 a = pixels[y * width + (hasLeft ? left : right)];
            Color32 b = pixels[y * width + (hasRight ? right : left)];
            for (int x = xMin; x <= xMax; x++)
            {
                float t = (float)(x - left) / (right - left);
                pixels[y * width + x] = new Color32(
                    (byte)Mathf.RoundToInt(a.r + (b.r - a.r) * t),
                    (byte)Mathf.RoundToInt(a.g + (b.g - a.g) * t),
                    (byte)Mathf.RoundToInt(a.b + (b.b - a.b) * t),
                    (byte)Mathf.RoundToInt(a.a + (b.a - a.a) * t));
            }
        }
    }

    public static void EraseWithBoundaryBlend(Color32[] pixels, int width, int xMin, int xMax, int yMin, int yMax)
    {
        if (pixels == null || width <= 0)
            return;

        int height = pixels.Length / width;
        xMin = Mathf.Max(0, xMin);
        xMax = Mathf.Min(width - 1, xMax);
        yMin = Mathf.Max(0, yMin);
        yMax = Mathf.Min(height - 1, yMax);
        if (xMin > xMax || yMin > yMax)
            return;

        int left = xMin - 1, right = xMax + 1, bottom = yMin - 1, top = yMax + 1;
        if (left < 0 || right >= width || bottom < 0 || top >= height)
        {
            EraseWithRowBlend(pixels, width, xMin, xMax, yMin, yMax);
            return;
        }

        Color P(int x, int y) => pixels[y * width + x];
        Color c00 = P(left, bottom), c10 = P(right, bottom), c01 = P(left, top), c11 = P(right, top);
        var result = new Color32[(xMax - xMin + 1) * (yMax - yMin + 1)];
        int i = 0;
        for (int y = yMin; y <= yMax; y++)
        {
            float v = (float)(y - bottom) / (top - bottom);
            Color l = P(left, y), r = P(right, y);
            for (int x = xMin; x <= xMax; x++)
            {
                float u = (float)(x - left) / (right - left);
                Color c = (1 - u) * l + u * r + (1 - v) * P(x, bottom) + v * P(x, top)
                    - ((1 - u) * (1 - v) * c00 + u * (1 - v) * c10 + (1 - u) * v * c01 + u * v * c11);
                result[i++] = new Color32(ToByte(c.r), ToByte(c.g), ToByte(c.b), ToByte(c.a));
            }
        }

        i = 0;
        for (int y = yMin; y <= yMax; y++)
            for (int x = xMin; x <= xMax; x++)
                pixels[y * width + x] = result[i++];
    }

    private static byte ToByte(float value)
    {
        return (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
    }
}
