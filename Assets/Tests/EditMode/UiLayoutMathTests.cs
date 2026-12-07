using NUnit.Framework;
using UnityEngine;

public class UiLayoutMathTests
{
    private const float Tolerance = 0.01f;
    private static readonly Vector2 Screen1080 = new Vector2(1920f, 1080f);

    [Test]
    public void Rect_CenterAnchored()
    {
        AssertRect(new Rect(910f, 515f, 100f, 50f),
            UiLayoutMath.GetRect(Half, Half, Half, Vector2.zero, new Vector2(100f, 50f), Screen1080));
    }

    [Test]
    public void Rect_TopRightAnchored_NegativeOffset()
    {
        AssertRect(new Rect(1808f, 944f, 72f, 72f),
            UiLayoutMath.GetRect(Vector2.one, Vector2.one, Half, new Vector2(-76f, -100f), new Vector2(72f, 72f), Screen1080));
    }

    [Test]
    public void Rect_Stretched_WithInset()
    {
        AssertRect(new Rect(4f, 4f, 352f, 36f),
            UiLayoutMath.GetRect(Vector2.zero, Vector2.one, Half, Vector2.zero, new Vector2(-8f, -8f), new Vector2(360f, 44f)));
    }

    [Test]
    public void RectInCanvas_NestedChild()
    {
        RectTransform canvas = new GameObject("Canvas", typeof(RectTransform)).GetComponent<RectTransform>();
        try
        {
            RectTransform parent = NewChild("Parent", canvas, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -50f), new Vector2(200f, 100f));
            RectTransform child = NewChild("Child", parent, Half, Half, new Vector2(10f, 0f), new Vector2(20f, 20f));

            AssertRect(new Rect(100f, 930f, 200f, 100f), UiLayoutMath.GetRectInCanvas(parent, canvas, Screen1080));
            AssertRect(new Rect(200f, 970f, 20f, 20f), UiLayoutMath.GetRectInCanvas(child, canvas, Screen1080));
        }
        finally
        {
            Object.DestroyImmediate(canvas.gameObject);
        }
    }

    [Test]
    public void Overlaps_TouchingEdgesDoNotCount()
    {
        Assert.IsTrue(UiLayoutMath.Overlaps(new Rect(0f, 0f, 10f, 10f), new Rect(5f, 5f, 10f, 10f)));
        Assert.IsFalse(UiLayoutMath.Overlaps(new Rect(0f, 0f, 10f, 10f), new Rect(10f, 0f, 10f, 10f)));
    }

    [Test]
    public void IsInside_RespectsMargin()
    {
        Assert.IsFalse(UiLayoutMath.IsInside(new Rect(30f, 0f, 10f, 10f), Screen1080, 40f));
        Assert.IsTrue(UiLayoutMath.IsInside(new Rect(40f, 40f, 10f, 10f), Screen1080, 40f));
        Assert.IsFalse(UiLayoutMath.IsInside(new Rect(1900f, 500f, 30f, 10f), Screen1080, 0f));
    }

    [Test]
    public void Union_CoversBoth()
    {
        AssertRect(new Rect(0f, 0f, 25f, 15f), UiLayoutMath.Union(new Rect(0f, 0f, 10f, 10f), new Rect(20f, 5f, 5f, 10f)));
    }

    [Test]
    public void CanvasSize_MatchHeight_WidthFollowsAspect()
    {
        AssertVector(new Vector2(1728f, 1080f), UiLayoutMath.GetCanvasSize(Screen1080, 1f, 16f / 10f));
        AssertVector(new Vector2(1920f, 1080f), UiLayoutMath.GetCanvasSize(Screen1080, 1f, 16f / 9f));
        AssertVector(new Vector2(2520f, 1080f), UiLayoutMath.GetCanvasSize(Screen1080, 1f, 21f / 9f));
    }

    [Test]
    public void CanvasSize_MatchHalf_ShrinksHeightOnUltrawide()
    {
        Assert.Less(UiLayoutMath.GetCanvasSize(Screen1080, 0.5f, 21f / 9f).y, 1080f);
    }

    private static Vector2 Half => new Vector2(0.5f, 0.5f);

    private static RectTransform NewChild(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    private static void AssertRect(Rect expected, Rect actual)
    {
        Assert.AreEqual(expected.x, actual.x, Tolerance, "x");
        Assert.AreEqual(expected.y, actual.y, Tolerance, "y");
        Assert.AreEqual(expected.width, actual.width, Tolerance, "width");
        Assert.AreEqual(expected.height, actual.height, Tolerance, "height");
    }

    private static void AssertVector(Vector2 expected, Vector2 actual)
    {
        Assert.AreEqual(expected.x, actual.x, 0.5f, "x");
        Assert.AreEqual(expected.y, actual.y, 0.5f, "y");
    }
}
