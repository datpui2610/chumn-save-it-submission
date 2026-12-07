using NUnit.Framework;

public class ShopRowPunchTests
{
    private const float Duration = 0.15f;

    [TestCase(0f, 1f)]
    [TestCase(0.075f, 1.06f)]
    [TestCase(0.15f, 1f)]
    [TestCase(1f, 1f)]
    [TestCase(-1f, 1f)]
    public void PunchScale(float t, float expected)
    {
        Assert.AreEqual(expected, ShopRowPunch.GetPunchScale(t, Duration), 0.0001f);
    }

    [TestCase(0f, 0.35f)]
    [TestCase(0.15f, 0f)]
    [TestCase(2f, 0f)]
    public void FlashAlpha(float t, float expected)
    {
        Assert.AreEqual(expected, ShopRowPunch.GetFlashAlpha(t, Duration), 0.0001f);
    }
}
