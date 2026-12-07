using NUnit.Framework;

public class EffectCleanupTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void Lifetime_IsLongestClip_PlusMargin()
    {
        float expected = 1.2f + EffectCleanup.EndMargin;
        Assert.AreEqual(expected, EffectCleanup.GetLifetime(new[] { 0.5f, 1.2f }), Tolerance);
    }

    [Test]
    public void Lifetime_NoClip_UsesDefault()
    {
        Assert.AreEqual(EffectCleanup.DefaultLifetime, EffectCleanup.GetLifetime(null), Tolerance);
        Assert.AreEqual(EffectCleanup.DefaultLifetime, EffectCleanup.GetLifetime(new float[0]), Tolerance);
    }
}
