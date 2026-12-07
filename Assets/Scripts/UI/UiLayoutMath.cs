using UnityEngine;

public static class UiLayoutMath
{
    public static Rect GetRect(Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 parentSize)
    {
        Vector2 anchorMinPoint = Vector2.Scale(anchorMin, parentSize);
        Vector2 anchorMaxPoint = Vector2.Scale(anchorMax, parentSize);

        Vector2 size = (anchorMaxPoint - anchorMinPoint) + sizeDelta;
        Vector2 pivotPoint = new Vector2(
            Mathf.Lerp(anchorMinPoint.x, anchorMaxPoint.x, pivot.x),
            Mathf.Lerp(anchorMinPoint.y, anchorMaxPoint.y, pivot.y)) + anchoredPosition;

        return new Rect(pivotPoint - Vector2.Scale(size, pivot), size);
    }

    public static Rect GetRectInCanvas(RectTransform rt, RectTransform canvas, Vector2 canvasSize)
    {
        if (rt == canvas)
            return new Rect(Vector2.zero, canvasSize);

        RectTransform parent = rt.parent as RectTransform;
        Rect parentRect = parent == null || parent == canvas
            ? new Rect(Vector2.zero, canvasSize)
            : GetRectInCanvas(parent, canvas, canvasSize);

        Rect local = GetRect(rt.anchorMin, rt.anchorMax, rt.pivot, rt.anchoredPosition, rt.sizeDelta, parentRect.size);
        return new Rect(parentRect.position + local.position, local.size);
    }

    public static bool Overlaps(Rect a, Rect b)
    {
        return a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;
    }

    public static bool IsInside(Rect inner, Vector2 parentSize, float margin)
    {
        return inner.xMin >= margin
            && inner.yMin >= margin
            && inner.xMax <= parentSize.x - margin
            && inner.yMax <= parentSize.y - margin;
    }

    public static Rect Union(Rect a, Rect b)
    {
        return Rect.MinMaxRect(
            Mathf.Min(a.xMin, b.xMin),
            Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax),
            Mathf.Max(a.yMax, b.yMax));
    }

    public static Vector2 GetCanvasSize(Vector2 referenceResolution, float match, float aspect)
    {
        Vector2 screen = new Vector2(aspect * referenceResolution.y, referenceResolution.y);

        float logWidth = Mathf.Log(screen.x / referenceResolution.x, 2f);
        float logHeight = Mathf.Log(screen.y / referenceResolution.y, 2f);
        float scale = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, match));

        return screen / scale;
    }
}
