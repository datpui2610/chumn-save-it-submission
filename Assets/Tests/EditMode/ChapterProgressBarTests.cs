using NUnit.Framework;

public class ChapterProgressBarTests
{
    [Test]
    public void Progress_StartOfChapter_IsZero()
    {
        Assert.AreEqual(0f, ChapterProgressUI.GetProgress(11, 11, 20, 10, 10), 1e-4f);
    }

    [Test]
    public void Progress_MovesWithMeteorsDestroyed()
    {
        Assert.AreEqual(0.25f, ChapterProgressUI.GetProgress(3, 1, 10, 10, 5), 1e-4f);
        Assert.AreEqual(0.3f, ChapterProgressUI.GetProgress(3, 1, 10, 10, 0), 1e-4f);
    }

    [Test]
    public void Progress_LastWaveCleared_IsFull()
    {
        Assert.AreEqual(1f, ChapterProgressUI.GetProgress(30, 21, 30, 12, 0), 1e-4f);
    }

    [Test]
    public void Progress_BeyondChapter_ClampsToFull()
    {
        Assert.AreEqual(1f, ChapterProgressUI.GetProgress(35, 21, 30, 12, 12), 1e-4f);
    }

    [Test]
    public void Progress_NoMeteorsYet_CountsAsWaveStart()
    {
        Assert.AreEqual(0.4f, ChapterProgressUI.GetProgress(5, 1, 10, 0, 0), 1e-4f);
    }

    [Test]
    public void WaveInChapter_Label()
    {
        Assert.AreEqual(3, ChapterProgressUI.GetWaveInChapter(13, 11));
        Assert.AreEqual(10, ChapterProgressUI.GetWaveInChapter(20, 11));
    }

    [Test]
    public void BossMarker_CentersOnBossWave()
    {
        Assert.AreEqual(0.45f, ChapterProgressUI.GetMarkerPosition(5, 1, 10), 1e-4f);
        Assert.AreEqual(0.95f, ChapterProgressUI.GetMarkerPosition(20, 11, 20), 1e-4f);
    }

    [Test]
    public void IsEndless_AfterFinalWave()
    {
        Assert.IsFalse(ChapterProgressUI.IsEndless(30, 30));
        Assert.IsTrue(ChapterProgressUI.IsEndless(31, 30));
    }

    [Test]
    public void MarkerState_FarNearPassed()
    {
        Assert.AreEqual(ChapterProgressUI.MarkerState.Far, ChapterProgressUI.GetMarkerState(1, 5));
        Assert.AreEqual(ChapterProgressUI.MarkerState.Far, ChapterProgressUI.GetMarkerState(3, 5));
        Assert.AreEqual(ChapterProgressUI.MarkerState.Near, ChapterProgressUI.GetMarkerState(4, 5));
        Assert.AreEqual(ChapterProgressUI.MarkerState.Near, ChapterProgressUI.GetMarkerState(5, 5));
        Assert.AreEqual(ChapterProgressUI.MarkerState.Passed, ChapterProgressUI.GetMarkerState(6, 5));
    }

    [Test]
    public void MarkerScale_NearIsBiggerAndPulses()
    {
        float far = ChapterProgressUI.GetMarkerScale(ChapterProgressUI.MarkerState.Far, 0f);
        float nearLow = ChapterProgressUI.GetMarkerScale(ChapterProgressUI.MarkerState.Near, 0f);
        float nearHigh = ChapterProgressUI.GetMarkerScale(ChapterProgressUI.MarkerState.Near, ChapterProgressUI.PulsePeriod * 0.25f);
        Assert.Greater(nearLow, far);
        Assert.Greater(nearHigh, nearLow, "Gần Boss thì cục thiên thạch nhấp nháy to nhỏ");
        Assert.AreEqual(far, ChapterProgressUI.GetMarkerScale(ChapterProgressUI.MarkerState.Far, 0.3f), 1e-4f, "Xa thì đứng yên");
    }

    [Test]
    public void MarkerAlpha_NearIsBrightest()
    {
        Assert.AreEqual(1f, ChapterProgressUI.GetMarkerAlpha(ChapterProgressUI.MarkerState.Near), 1e-4f);
        Assert.Less(ChapterProgressUI.GetMarkerAlpha(ChapterProgressUI.MarkerState.Far), 1f);
        Assert.Less(ChapterProgressUI.GetMarkerAlpha(ChapterProgressUI.MarkerState.Passed), ChapterProgressUI.GetMarkerAlpha(ChapterProgressUI.MarkerState.Far));
    }

    [Test]
    public void PlateAlpha_DimsUnderWarning()
    {
        Assert.AreEqual(1f, ChapterProgressUI.GetPlateAlpha(1f, false), 1e-4f);
        Assert.AreEqual(ChapterProgressUI.UnderWarningAlpha, ChapterProgressUI.GetPlateAlpha(1f, true), 1e-4f);
        Assert.AreEqual(0f, ChapterProgressUI.GetPlateAlpha(0f, true), 1e-4f, "Đang ẩn (Shop) thì vẫn ẩn");
    }
}
