using NUnit.Framework;

public class MenuTextTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void BestWave_EmptyWithoutRecord()
    {
        Assert.AreEqual("", BestWaveText.Format(0));
        Assert.AreEqual(Loc.Format("menu.bestwave", 12), BestWaveText.Format(12));
    }

    [Test]
    public void SceneFader_FadesInOneDuration()
    {
        Assert.AreEqual(0f, SceneFader.GetFadeOutAlpha(0f), Tolerance);
        Assert.AreEqual(1f, SceneFader.GetFadeOutAlpha(SceneFader.FadeDuration), Tolerance);
        Assert.AreEqual(1f, SceneFader.GetFadeInAlpha(0f), Tolerance);
        Assert.AreEqual(0f, SceneFader.GetFadeInAlpha(SceneFader.FadeDuration), Tolerance);
    }
}
