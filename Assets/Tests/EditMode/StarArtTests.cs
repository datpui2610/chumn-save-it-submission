using NUnit.Framework;
using UnityEngine;

public class StarArtTests
{
    [Test]
    public void Paint_NineByNine_TransparentCorners_GoldCenter()
    {
        Color32[] pixels = StarArt.Paint();
        Assert.AreEqual(9, StarArt.Size);
        Assert.AreEqual(81, pixels.Length);

        foreach (int i in new[] { 0, 8, 72, 80 })
            Assert.AreEqual(0, pixels[i].a, "Góc ô " + i + " trong suốt");

        Color32 center = pixels[4 * 9 + 4];
        Assert.AreEqual(255, center.a);
        Assert.Greater(center.r, 200);
        Assert.Greater(center.g, 150);
        Assert.Less(center.b, 120);
    }

    [Test]
    public void GroupOffsets_CenterIconAndNumberTogether()
    {
        Vector2 offsets = StarAmountLabel.GetGroupOffsets(40f, 60f, 10f);
        Assert.AreEqual(-35f, offsets.x, 0.001f, "Tâm icon");
        Assert.AreEqual(25f, offsets.y, 0.001f, "Tâm chữ");
    }
}
