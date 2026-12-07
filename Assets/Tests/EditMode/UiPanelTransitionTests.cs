using NUnit.Framework;

public class UiPanelTransitionTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void OpenScale_StartsSmall_EndsAtOne()
    {
        Assert.AreEqual(0.9f, UiPanelTransition.GetOpenScale(0f), Tolerance);
        Assert.AreEqual(1f, UiPanelTransition.GetOpenScale(0.25f), Tolerance);
        Assert.AreEqual(1f, UiPanelTransition.GetOpenScale(10f), Tolerance);
    }

    [Test]
    public void OpenScale_OvershootsSlightly()
    {
        float max = 0f;
        for (int i = 0; i <= 100; i++)
            max = UnityEngine.Mathf.Max(max, UiPanelTransition.GetOpenScale(i * 0.0025f));

        Assert.Greater(max, 1f, "Phải nảy quá 1 một chút");
        Assert.LessOrEqual(max, 1.02f, "Nảy quá nhiều");
    }

    [Test]
    public void Close_FadesAndShrinks_In012Seconds()
    {
        Assert.AreEqual(1f, UiPanelTransition.GetCloseAlpha(0f), Tolerance);
        Assert.AreEqual(0f, UiPanelTransition.GetCloseAlpha(0.12f), Tolerance);
        Assert.AreEqual(1f, UiPanelTransition.GetCloseScale(0f), Tolerance);
        Assert.AreEqual(0.95f, UiPanelTransition.GetCloseScale(0.12f), Tolerance);
    }
}
