using NUnit.Framework;

public class BackgroundCoverTests
{
    [TestCase(60.69f, 60.44f, 1f)]
    [TestCase(60.69f, 54.4f, 1f)]
    [TestCase(60.69f, 80.59f, 1.3279f)]
    public void CoverScale(float backgroundWidth, float viewWidth, float expected)
    {
        Assert.AreEqual(expected, BackgroundManager.GetCoverScale(backgroundWidth, viewWidth), 0.001f);
    }

    [TestCase(0f, 60f, 0f)]
    [TestCase(29f, 60f, 29f)]
    [TestCase(30f, 60f, -30f)]
    [TestCase(31f, 60f, -29f)]
    [TestCase(-31f, 60f, 29f)]
    [TestCase(95f, 60f, -25f)]
    public void WrapOffset_StaysWithinHalfTile(float offset, float tileWidth, float expected)
    {
        Assert.AreEqual(expected, BackgroundManager.WrapOffset(offset, tileWidth), 0.001f);
    }

    [Test]
    public void TiledStrip_AlwaysCoversView_AcrossWholeCycle()
    {
        const float tileWidth = 60.69f;
        const float viewWidth = 60.44f;
        for (float raw = -200f; raw < 200f; raw += 0.37f)
        {
            float offset = BackgroundManager.WrapOffset(raw, tileWidth);
            float stripHalf = tileWidth * BackgroundManager.TileCount * 0.5f;
            Assert.LessOrEqual(offset - stripHalf, -viewWidth * 0.5f, "Lộ mép trái ở độ lệch " + offset);
            Assert.GreaterOrEqual(offset + stripHalf, viewWidth * 0.5f, "Lộ mép phải ở độ lệch " + offset);
        }
    }
}
