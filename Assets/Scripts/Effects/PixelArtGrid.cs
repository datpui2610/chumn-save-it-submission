using System.Collections.Generic;
using UnityEngine;

public static class PixelArtGrid
{
    public struct GridFit
    {
        public float period;
        public float offset;
    }

    private const float MinPeriod = 3f;
    private const float MaxPeriod = 14f;
    private const float PeriodStep = 0.002f;
    private const float HarmonicScore = 0.75f;
    private const byte OpaqueAlpha = 128;
    private const int PaletteIterations = 14;
    private const int PaletteSeed = 2610;

    public static float[] ColumnEdges(Color32[] pixels, int width, int height)
    {
        var edges = new float[width];

        for (int y = 0; y < height; y++)
        {
            for (int x = 1; x < width; x++)
                edges[x] += EdgeStrength(pixels[y * width + x - 1], pixels[y * width + x]);
        }

        return edges;
    }

    public static float[] RowEdges(Color32[] pixels, int width, int height)
    {
        var edges = new float[height];

        for (int y = 1; y < height; y++)
        {
            for (int x = 0; x < width; x++)
                edges[y] += EdgeStrength(pixels[(y - 1) * width + x], pixels[y * width + x]);
        }

        return edges;
    }

    private static float EdgeStrength(Color32 a, Color32 b)
    {
        if (a.a < OpaqueAlpha || b.a < OpaqueAlpha)
            return 0f;

        return Mathf.Abs(Luminance(a) - Luminance(b));
    }

    private static float Luminance(Color32 c)
    {
        return 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
    }

    public static GridFit FindGrid(float[] edges)
    {
        int count = Mathf.RoundToInt((MaxPeriod - MinPeriod) / PeriodStep) + 1;
        var scores = new double[count];
        double best = 0d;

        for (int i = 0; i < count; i++)
        {
            scores[i] = Spectrum(edges, MinPeriod + i * PeriodStep, out _, out _);
            if (scores[i] > best)
                best = scores[i];
        }

        float period = MinPeriod;
        for (int i = 1; i < count - 1; i++)
        {
            bool isPeak = scores[i] >= scores[i - 1] && scores[i] >= scores[i + 1];
            if (isPeak && scores[i] >= best * HarmonicScore)
                period = MinPeriod + i * PeriodStep;
        }

        Spectrum(edges, period, out double re, out double im);
        float offset = (float)(System.Math.Atan2(im, re) / (2d * System.Math.PI)) * period;
        if (offset < 0f)
            offset += period;

        return new GridFit { period = period, offset = offset };
    }

    private static double Spectrum(float[] edges, float period, out double re, out double im)
    {
        re = 0d;
        im = 0d;
        double step = 2d * System.Math.PI / period;

        for (int x = 0; x < edges.Length; x++)
        {
            double angle = step * x;
            re += edges[x] * System.Math.Cos(angle);
            im += edges[x] * System.Math.Sin(angle);
        }

        return System.Math.Sqrt(re * re + im * im);
    }

    public static Color32[] SampleCells(Color32[] pixels, int width, int height, GridFit gridX, GridFit gridY, out int columns, out int rows)
    {
        columns = Mathf.CeilToInt((width - gridX.offset) / gridX.period) + 1;
        rows = Mathf.CeilToInt((height - gridY.offset) / gridY.period) + 1;

        var cells = new Color32[columns * rows];
        var reds = new List<byte>();
        var greens = new List<byte>();
        var blues = new List<byte>();

        for (int row = 0; row < rows; row++)
        {
            float cellBottom = gridY.offset + (row - 1) * gridY.period;
            int yMin = Mathf.RoundToInt(cellBottom + gridY.period * 0.25f);
            int yMax = Mathf.RoundToInt(cellBottom + gridY.period * 0.75f);

            for (int column = 0; column < columns; column++)
            {
                float cellLeft = gridX.offset + (column - 1) * gridX.period;
                int xMin = Mathf.RoundToInt(cellLeft + gridX.period * 0.25f);
                int xMax = Mathf.RoundToInt(cellLeft + gridX.period * 0.75f);

                reds.Clear();
                greens.Clear();
                blues.Clear();
                int total = 0;

                for (int y = Mathf.Max(yMin, 0); y <= yMax && y < height; y++)
                {
                    for (int x = Mathf.Max(xMin, 0); x <= xMax && x < width; x++)
                    {
                        total++;
                        Color32 pixel = pixels[y * width + x];
                        if (pixel.a < OpaqueAlpha)
                            continue;

                        reds.Add(pixel.r);
                        greens.Add(pixel.g);
                        blues.Add(pixel.b);
                    }
                }

                if (total == 0 || reds.Count * 2 < total)
                    continue;

                cells[row * columns + column] = new Color32(Median(reds), Median(greens), Median(blues), 255);
            }
        }

        return cells;
    }

    private static byte Median(List<byte> values)
    {
        values.Sort();
        return values[values.Count / 2];
    }

    public static Color32[] ReducePalette(Color32[] cells, int colorCount)
    {
        var result = (Color32[])cells.Clone();
        var opaque = new List<int>();
        var distinct = new HashSet<int>();

        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i].a == 0)
                continue;

            opaque.Add(i);
            distinct.Add(cells[i].r << 16 | cells[i].g << 8 | cells[i].b);
        }

        if (distinct.Count <= colorCount)
            return result;

        Vector3[] centers = PickStartColors(cells, opaque, colorCount);
        var labels = new int[opaque.Count];

        for (int iteration = 0; iteration < PaletteIterations; iteration++)
        {
            var sums = new Vector3[colorCount];
            var counts = new int[colorCount];

            for (int i = 0; i < opaque.Count; i++)
            {
                Vector3 color = ToVector(cells[opaque[i]]);
                int label = NearestCenter(centers, colorCount, color);
                labels[i] = label;
                sums[label] += color;
                counts[label]++;
            }

            for (int c = 0; c < colorCount; c++)
            {
                if (counts[c] > 0)
                    centers[c] = sums[c] / counts[c];
            }
        }

        for (int i = 0; i < opaque.Count; i++)
        {
            Vector3 center = centers[labels[i]];
            result[opaque[i]] = new Color32(
                (byte)Mathf.RoundToInt(center.x),
                (byte)Mathf.RoundToInt(center.y),
                (byte)Mathf.RoundToInt(center.z),
                255);
        }

        return result;
    }

    private static Vector3[] PickStartColors(Color32[] cells, List<int> opaque, int colorCount)
    {
        var random = new System.Random(PaletteSeed);
        var centers = new Vector3[colorCount];
        centers[0] = ToVector(cells[opaque[random.Next(opaque.Count)]]);
        var distances = new double[opaque.Count];

        for (int c = 1; c < colorCount; c++)
        {
            double total = 0d;
            for (int i = 0; i < opaque.Count; i++)
            {
                Vector3 color = ToVector(cells[opaque[i]]);
                distances[i] = (color - centers[NearestCenter(centers, c, color)]).sqrMagnitude;
                total += distances[i];
            }

            double pick = random.NextDouble() * total;
            int chosen = 0;
            for (int i = 0; i < opaque.Count; i++)
            {
                pick -= distances[i];
                if (pick <= 0d)
                {
                    chosen = i;
                    break;
                }
            }

            centers[c] = ToVector(cells[opaque[chosen]]);
        }

        return centers;
    }

    private static int NearestCenter(Vector3[] centers, int count, Vector3 color)
    {
        int best = 0;
        float bestDistance = float.MaxValue;

        for (int c = 0; c < count; c++)
        {
            float distance = (color - centers[c]).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = c;
            }
        }

        return best;
    }

    private static Vector3 ToVector(Color32 color)
    {
        return new Vector3(color.r, color.g, color.b);
    }

    public static int GetBodyTopRow(Color32[] cells, int columns, int rows)
    {
        var tops = new List<int>();

        for (int column = 0; column < columns; column++)
        {
            for (int row = rows - 1; row >= 0; row--)
            {
                if (cells[row * columns + column].a == 0)
                    continue;

                tops.Add(row);
                break;
            }
        }

        if (tops.Count == 0)
            return -1;

        tops.Sort();
        return tops[tops.Count / 2];
    }

    public static Color32[] PaintCells(Color32[] cells, int columns, int rows, int cellSize, int outputWidth, int outputHeight, int shiftColumns, int shiftRows)
    {
        var output = new Color32[outputWidth * outputHeight];

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Color32 cell = cells[row * columns + column];
                if (cell.a == 0)
                    continue;

                int left = (column + shiftColumns) * cellSize;
                int bottom = (row + shiftRows) * cellSize;

                for (int y = Mathf.Max(bottom, 0); y < bottom + cellSize && y < outputHeight; y++)
                {
                    for (int x = Mathf.Max(left, 0); x < left + cellSize && x < outputWidth; x++)
                        output[y * outputWidth + x] = cell;
                }
            }
        }

        return output;
    }

    public static bool IsEvenGrid(Color32[] pixels, int width, int height, int cellSize)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color32 pixel = pixels[y * width + x];
                Color32 first = pixels[y / cellSize * cellSize * width + x / cellSize * cellSize];

                bool bothClear = pixel.a == 0 && first.a == 0;
                bool same = pixel.r == first.r && pixel.g == first.g && pixel.b == first.b && pixel.a == first.a;
                if (!bothClear && !same)
                    return false;
            }
        }

        return true;
    }

    public static void PixelateRect(Color32[] pixels, int width, int height, RectInt rect, int cellWidth, int cellHeight, int paletteSize)
    {
        cellWidth = Mathf.Max(1, cellWidth);
        cellHeight = Mathf.Max(1, cellHeight);
        int xMinRect = Mathf.Max(0, rect.xMin), yMinRect = Mathf.Max(0, rect.yMin);
        int xMaxRect = Mathf.Min(width, rect.xMax), yMaxRect = Mathf.Min(height, rect.yMax);
        if (xMaxRect <= xMinRect || yMaxRect <= yMinRect)
            return;

        int columns = Mathf.CeilToInt((xMaxRect - xMinRect) / (float)cellWidth);
        int rows = Mathf.CeilToInt((yMaxRect - yMinRect) / (float)cellHeight);
        var cells = new Color32[columns * rows];
        var reds = new List<byte>();
        var greens = new List<byte>();
        var blues = new List<byte>();

        for (int row = 0; row < rows; row++)
        {
            int y0 = yMinRect + row * cellHeight;
            int y1 = Mathf.Min(y0 + cellHeight, yMaxRect);
            GetSampleRange(y0, y1, out int sy0, out int sy1);

            for (int column = 0; column < columns; column++)
            {
                int x0 = xMinRect + column * cellWidth;
                int x1 = Mathf.Min(x0 + cellWidth, xMaxRect);
                GetSampleRange(x0, x1, out int sx0, out int sx1);

                reds.Clear();
                greens.Clear();
                blues.Clear();
                int total = 0;

                for (int y = sy0; y < sy1; y++)
                {
                    for (int x = sx0; x < sx1; x++)
                    {
                        total++;
                        Color32 pixel = pixels[y * width + x];
                        if (pixel.a < OpaqueAlpha)
                            continue;

                        reds.Add(pixel.r);
                        greens.Add(pixel.g);
                        blues.Add(pixel.b);
                    }
                }

                if (total == 0 || reds.Count * 2 < total)
                    continue;

                cells[row * columns + column] = new Color32(Median(reds), Median(greens), Median(blues), 255);
            }
        }

        cells = ReducePalette(cells, Mathf.Max(1, paletteSize));

        for (int y = yMinRect; y < yMaxRect; y++)
        {
            int row = (y - yMinRect) / cellHeight;
            for (int x = xMinRect; x < xMaxRect; x++)
            {
                int column = (x - xMinRect) / cellWidth;
                Color32 cell = cells[row * columns + column];
                pixels[y * width + x] = cell.a == 0 ? new Color32(0, 0, 0, 0) : cell;
            }
        }
    }

    private static void GetSampleRange(int start, int end, out int sampleStart, out int sampleEnd)
    {
        int size = end - start;
        if (size >= 4)
        {
            sampleStart = start + Mathf.RoundToInt(size * 0.25f);
            sampleEnd = start + Mathf.RoundToInt(size * 0.75f);
        }
        else
        {
            sampleStart = start;
            sampleEnd = end;
        }
    }

    public static Color32[] Downsample(Color32[] pixels, int width, int height, int columns, int rows)
    {
        var cells = new Color32[columns * rows];
        for (int cy = 0; cy < rows; cy++)
        {
            for (int cx = 0; cx < columns; cx++)
            {
                int x = Mathf.Clamp(Mathf.FloorToInt((cx + 0.5f) * width / columns), 0, width - 1);
                int y = Mathf.Clamp(Mathf.FloorToInt((cy + 0.5f) * height / rows), 0, height - 1);
                Color32 c = pixels[y * width + x];
                cells[cy * columns + cx] = c.a < 128 ? new Color32(0, 0, 0, 0) : new Color32(c.r, c.g, c.b, 255);
            }
        }

        return cells;
    }

    public static bool IsEvenGridRect(Color32[] pixels, int width, RectInt rect, int cellWidth, int cellHeight)
    {
        int columns = rect.width / Mathf.Max(1, cellWidth);
        int rows = rect.height / Mathf.Max(1, cellHeight);

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int x0 = rect.xMin + column * cellWidth;
                int y0 = rect.yMin + row * cellHeight;
                Color32 first = pixels[y0 * width + x0];

                for (int y = y0; y < y0 + cellHeight; y++)
                {
                    for (int x = x0; x < x0 + cellWidth; x++)
                    {
                        Color32 pixel = pixels[y * width + x];
                        bool bothClear = pixel.a == 0 && first.a == 0;
                        bool same = pixel.r == first.r && pixel.g == first.g && pixel.b == first.b && pixel.a == first.a;
                        if (!bothClear && !same)
                            return false;
                    }
                }
            }
        }

        return true;
    }
}
