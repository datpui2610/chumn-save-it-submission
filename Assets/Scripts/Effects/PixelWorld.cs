using UnityEngine;

public static class PixelWorld
{
    public const float CellSize = 0.1064f;

    public static int GetTexelsPerCell(float pixelsPerUnit, float worldScale)
    {
        float scale = Mathf.Abs(worldScale);
        if (scale < 0.0001f)
            return 1;

        return Mathf.Max(1, Mathf.RoundToInt(CellSize * pixelsPerUnit / scale));
    }

    public static Vector2Int GetTexelsPerCell(float pixelsPerUnit, Vector2 worldScale)
    {
        return new Vector2Int(
            GetTexelsPerCell(pixelsPerUnit, worldScale.x),
            GetTexelsPerCell(pixelsPerUnit, worldScale.y));
    }
}
