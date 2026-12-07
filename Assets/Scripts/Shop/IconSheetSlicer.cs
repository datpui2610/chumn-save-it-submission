using System.Collections.Generic;
using UnityEngine;

public static class IconSheetSlicer
{
    public static bool HasTransparency(Color32[] pixels, byte alphaThreshold)
    {
        foreach (Color32 p in pixels)
        {
            if (p.a <= alphaThreshold)
                return true;
        }

        return false;
    }

    public static RectInt[] SliceGrid(Color32[] pixels, int width, int height, int columns, int rows, byte alphaThreshold, int minComponentSize)
    {
        var cells = new RectInt[columns * rows];
        var hasCell = new bool[cells.Length];
        var rowComponents = new List<RectInt>[rows];
        for (int r = 0; r < rows; r++) rowComponents[r] = new List<RectInt>();

        float cellWidth = (float)width / columns;
        float cellHeight = (float)height / rows;

        foreach (RectInt bounds in FindComponents(pixels, width, height, alphaThreshold, minComponentSize))
        {
            int rowFromBottom = Mathf.Clamp(Mathf.FloorToInt(bounds.center.y / cellHeight), 0, rows - 1);
            rowComponents[rows - 1 - rowFromBottom].Add(bounds);
        }

        for (int row = 0; row < rows; row++)
        {
            List<RectInt> pieces = MergeHorizontalOverlaps(rowComponents[row]);

            if (pieces.Count == columns)
            {
                for (int column = 0; column < columns; column++)
                {
                    cells[row * columns + column] = pieces[column];
                    hasCell[row * columns + column] = true;
                }

                continue;
            }

            foreach (RectInt bounds in rowComponents[row])
            {
                int column = Mathf.Clamp(Mathf.FloorToInt(bounds.center.x / cellWidth), 0, columns - 1);
                int cell = row * columns + column;
                cells[cell] = hasCell[cell] ? Union(cells[cell], bounds) : bounds;
                hasCell[cell] = true;
            }
        }

        return cells;
    }

    private static List<RectInt> MergeHorizontalOverlaps(List<RectInt> components)
    {
        var sorted = new List<RectInt>(components);
        sorted.Sort((a, b) => a.xMin.CompareTo(b.xMin));

        var merged = new List<RectInt>();
        foreach (RectInt bounds in sorted)
        {
            int last = merged.Count - 1;
            if (last >= 0 && bounds.xMin < merged[last].xMax)
            {
                merged[last] = Union(merged[last], bounds);
            }
            else
            {
                merged.Add(bounds);
            }
        }

        return merged;
    }

    private static List<RectInt> FindComponents(Color32[] pixels, int width, int height, byte alphaThreshold, int minComponentSize)
    {
        var components = new List<RectInt>();
        var visited = new bool[pixels.Length];
        var stack = new Stack<int>();

        for (int start = 0; start < pixels.Length; start++)
        {
            if (visited[start] || pixels[start].a <= alphaThreshold)
                continue;

            int xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue, count = 0;
            visited[start] = true;
            stack.Push(start);

            while (stack.Count > 0)
            {
                int index = stack.Pop();
                int x = index % width;
                int y = index / width;
                count++;
                xMin = Mathf.Min(xMin, x);
                xMax = Mathf.Max(xMax, x);
                yMin = Mathf.Min(yMin, y);
                yMax = Mathf.Max(yMax, y);

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                            continue;

                        int n = ny * width + nx;
                        if (!visited[n] && pixels[n].a > alphaThreshold)
                        {
                            visited[n] = true;
                            stack.Push(n);
                        }
                    }
                }
            }

            if (count < minComponentSize)
                continue;

            components.Add(new RectInt(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1));
        }

        return components;
    }

    private static RectInt Union(RectInt a, RectInt b)
    {
        int xMin = Mathf.Min(a.xMin, b.xMin);
        int yMin = Mathf.Min(a.yMin, b.yMin);
        int xMax = Mathf.Max(a.xMax, b.xMax);
        int yMax = Mathf.Max(a.yMax, b.yMax);
        return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
    }
}
