using NUnit.Framework;
using UnityEngine;

public class DisplaySettingsTests
{
    private static Vector2Int[] Sizes(params int[] wh)
    {
        var list = new Vector2Int[wh.Length / 2];
        for (int i = 0; i < list.Length; i++) list[i] = new Vector2Int(wh[2 * i], wh[2 * i + 1]);
        return list;
    }

    [Test]
    public void Options_Keep16by9And16by10_Unique_Sorted_AtLeast720()
    {
        Vector2Int[] available = Sizes(
            800, 600,
            1280, 720,
            1920, 1080,
            1920, 1080,
            1680, 1050,
            1280, 1024,
            2560, 1080,
            1024, 576,
            1600, 900);

        CollectionAssert.AreEqual(Sizes(1280, 720, 1600, 900, 1680, 1050, 1920, 1080), DisplaySettings.GetOptions(available));
    }

    [Test]
    public void Options_NothingMatches_FallsBackToCurrentScreen()
    {
        Vector2Int[] options = DisplaySettings.GetOptions(Sizes(800, 600, 1280, 1024), new Vector2Int(1280, 1024));
        CollectionAssert.AreEqual(Sizes(1280, 1024), options);
    }

    [Test]
    public void Format_UsesTimesSign()
    {
        Assert.AreEqual("1920 × 1080", DisplaySettings.Format(new Vector2Int(1920, 1080)));
    }

    [TestCase(1920, 1080, 2)]
    [TestCase(1600, 900, 1)]
    [TestCase(1366, 768, 0)]
    [TestCase(3840, 2160, 2)]
    public void IndexOf_ExactOrNearest(int w, int h, int expected)
    {
        Vector2Int[] options = Sizes(1280, 720, 1600, 900, 1920, 1080);
        Assert.AreEqual(expected, DisplaySettings.IndexOf(options, new Vector2Int(w, h)));
    }

    [TestCase(0, 1, 1)]
    [TestCase(2, 1, 0)]
    [TestCase(0, -1, 2)]
    public void Step_WrapsAround(int index, int direction, int expected)
    {
        Assert.AreEqual(expected, DisplaySettings.Step(index, direction, 3));
    }
}
