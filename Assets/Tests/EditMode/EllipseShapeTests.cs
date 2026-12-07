using NUnit.Framework;
using UnityEngine;

public class EllipseShapeTests
{
    private static readonly Vector2 Center = new Vector2(360f, -220f);
    private static readonly Vector2 Radii = new Vector2(320f, 150f);

    [Test]
    public void Center_IsInside()
    {
        Assert.IsTrue(EllipseShape.IsInside(Center, Center, Radii));
    }

    [TestCase(310f, 0f, true)]
    [TestCase(330f, 0f, false)]
    [TestCase(0f, -140f, true)]
    [TestCase(0f, 160f, false)]
    [TestCase(300f, 100f, false)]
    public void EdgePoints(float dx, float dy, bool expected)
    {
        Vector2 point = Center + new Vector2(dx, dy);

        Assert.AreEqual(expected, EllipseShape.IsInside(point, Center, Radii));
    }

    [Test]
    public void RingSprite_HasRequestedSize_AndTransparentCenter()
    {
        Sprite sprite = EllipseShape.CreateRingSprite(64, 32, 3f, 0.2f);

        Assert.AreEqual(64f, sprite.rect.width);
        Assert.AreEqual(32f, sprite.rect.height);
        Assert.AreEqual(100f, sprite.pixelsPerUnit);
        Assert.AreEqual(0f, sprite.texture.GetPixel(32, 16).a, 0.01f, "Giữa vòng phải trong suốt");
        Assert.Greater(sprite.texture.GetPixel(32, 29).a, 0.5f, "Viền trên phải sáng");
    }
}
