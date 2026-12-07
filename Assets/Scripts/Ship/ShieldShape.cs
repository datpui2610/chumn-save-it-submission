using UnityEngine;

public class ShieldShape
{
    private const float InteriorAlpha = 0.16f;

    private readonly int width;
    private readonly int height;
    private readonly float cellSize;
    private readonly Vector2 origin;
    private readonly float[] distanceInCells;

    private ShieldShape(int width, int height, float cellSize, Vector2 origin, float[] distanceInCells)
    {
        this.width = width;
        this.height = height;
        this.cellSize = cellSize;
        this.origin = origin;
        this.distanceInCells = distanceInCells;
    }

    public static ShieldShape FromSprite(Sprite sprite, float cellSize, float padding)
    {
        Bounds bounds = sprite.bounds;
        Vector2 gridOrigin = (Vector2)bounds.min - Vector2.one * padding;
        int gridWidth = Mathf.CeilToInt((bounds.size.x + 2f * padding) / cellSize);
        int gridHeight = Mathf.CeilToInt((bounds.size.y + 2f * padding) / cellSize);

        bool[] solid = RasterizeTriangles(sprite.vertices, sprite.triangles, gridOrigin, cellSize, gridWidth, gridHeight);
        return new ShieldShape(gridWidth, gridHeight, cellSize, gridOrigin, DistanceField(solid, gridWidth, gridHeight));
    }

    public float DistanceToHull(Vector2 localPoint)
    {
        int x = Mathf.FloorToInt((localPoint.x - origin.x) / cellSize);
        int y = Mathf.FloorToInt((localPoint.y - origin.y) / cellSize);

        if (x < 0 || y < 0 || x >= width || y >= height)
            return float.PositiveInfinity;

        return ToLocalDistance(distanceInCells[y * width + x]);
    }

    private float ToLocalDistance(float cells)
    {
        return cells <= 0f ? 0f : Mathf.Max(0f, (cells - 0.5f) * cellSize);
    }

    public static bool IsInsideShell(float distanceToHull, float thickness, float extraRadius)
    {
        return distanceToHull <= thickness + extraRadius;
    }

    public Sprite CreateShellSprite(float thickness)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            float alpha = PixelFx.QuantizeAlpha(GetShellAlpha(ToLocalDistance(distanceInCells[i]), thickness, cellSize), 5);
            pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        Vector2 pivot = new Vector2(-origin.x / cellSize / width, -origin.y / cellSize / height);
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, 1f / cellSize);
    }

    private static float GetShellAlpha(float distance, float thickness, float softEdge)
    {
        if (distance <= 0f)
            return InteriorAlpha;

        if (distance <= thickness)
        {
            float k = distance / thickness;
            return Mathf.Lerp(InteriorAlpha, 1f, k * k);
        }

        return Mathf.Clamp01(1f - (distance - thickness) / softEdge);
    }

    public static bool[] RasterizeTriangles(Vector2[] vertices, ushort[] triangles, Vector2 gridOrigin, float cell, int gridWidth, int gridHeight)
    {
        var solid = new bool[gridWidth * gridHeight];

        for (int t = 0; t + 2 < triangles.Length; t += 3)
        {
            Vector2 a = vertices[triangles[t]];
            Vector2 b = vertices[triangles[t + 1]];
            Vector2 c = vertices[triangles[t + 2]];

            int xMin = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x, c.x) - gridOrigin.x) / cell));
            int xMax = Mathf.Min(gridWidth - 1, Mathf.FloorToInt((Mathf.Max(a.x, b.x, c.x) - gridOrigin.x) / cell));
            int yMin = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y, c.y) - gridOrigin.y) / cell));
            int yMax = Mathf.Min(gridHeight - 1, Mathf.FloorToInt((Mathf.Max(a.y, b.y, c.y) - gridOrigin.y) / cell));

            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    Vector2 center = gridOrigin + new Vector2((x + 0.5f) * cell, (y + 0.5f) * cell);
                    if (IsInTriangle(center, a, b, c))
                    {
                        solid[y * gridWidth + x] = true;
                    }
                }
            }
        }

        return solid;
    }

    public static float[] DistanceField(bool[] solid, int gridWidth, int gridHeight)
    {
        const float Diagonal = 1.41421356f;
        var d = new float[solid.Length];

        for (int i = 0; i < d.Length; i++)
        {
            d[i] = solid[i] ? 0f : float.PositiveInfinity;
        }

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int i = y * gridWidth + x;
                if (x > 0) d[i] = Mathf.Min(d[i], d[i - 1] + 1f);
                if (y > 0)
                {
                    d[i] = Mathf.Min(d[i], d[i - gridWidth] + 1f);
                    if (x > 0) d[i] = Mathf.Min(d[i], d[i - gridWidth - 1] + Diagonal);
                    if (x < gridWidth - 1) d[i] = Mathf.Min(d[i], d[i - gridWidth + 1] + Diagonal);
                }
            }
        }

        for (int y = gridHeight - 1; y >= 0; y--)
        {
            for (int x = gridWidth - 1; x >= 0; x--)
            {
                int i = y * gridWidth + x;
                if (x < gridWidth - 1) d[i] = Mathf.Min(d[i], d[i + 1] + 1f);
                if (y < gridHeight - 1)
                {
                    d[i] = Mathf.Min(d[i], d[i + gridWidth] + 1f);
                    if (x < gridWidth - 1) d[i] = Mathf.Min(d[i], d[i + gridWidth + 1] + Diagonal);
                    if (x > 0) d[i] = Mathf.Min(d[i], d[i + gridWidth - 1] + Diagonal);
                }
            }
        }

        return d;
    }

    private static bool IsInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(p, a, b);
        float d2 = Cross(p, b, c);
        float d3 = Cross(p, c, a);
        bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(hasNegative && hasPositive);
    }

    private static float Cross(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    }
}
