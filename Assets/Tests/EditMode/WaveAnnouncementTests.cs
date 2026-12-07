using NUnit.Framework;

public class WaveAnnouncementTests
{
    private const float Duration = 1.5f;
    private const float Tolerance = 0.0001f;

    [Test]
    public void Scale_StartsAtZero()
    {
        Assert.AreEqual(0f, WaveAnnouncementUI.GetScale(0f, Duration), Tolerance);
    }

    [Test]
    public void Scale_GrowsToPeak()
    {
        float early = WaveAnnouncementUI.GetScale(0.1f, Duration);
        float later = WaveAnnouncementUI.GetScale(0.2f, Duration);

        Assert.Greater(later, early);
        Assert.AreEqual(1.3f, WaveAnnouncementUI.GetScale(0.35f, Duration), Tolerance);
    }

    [Test]
    public void Scale_HoldsAtOneInTheMiddle()
    {
        Assert.AreEqual(1f, WaveAnnouncementUI.GetScale(0.8f, Duration), Tolerance);
    }

    [Test]
    public void Scale_ShrinksToZeroAtEnd()
    {
        float shrinking = WaveAnnouncementUI.GetScale(1.35f, Duration);

        Assert.Greater(shrinking, 0f);
        Assert.Less(shrinking, 1f);
        Assert.AreEqual(0f, WaveAnnouncementUI.GetScale(Duration, Duration), Tolerance);
        Assert.AreEqual(0f, WaveAnnouncementUI.GetScale(3f, Duration), Tolerance);
    }

    [Test]
    public void GetSubtitle_WithWind()
    {
        Assert.AreEqual(Loc.Get("wave.ready"), WaveAnnouncementUI.GetSubtitle(false, 0));
        Assert.AreEqual(Loc.Get("wave.boss"), WaveAnnouncementUI.GetSubtitle(true, 0));
        Assert.AreEqual(Loc.Get("wave.wind_right"), WaveAnnouncementUI.GetSubtitle(false, 1));
        Assert.AreEqual(Loc.Get("wave.wind_left"), WaveAnnouncementUI.GetSubtitle(false, -1));
        Assert.AreEqual(Loc.Format("wave.boss_with", Loc.Get("wave.wind_right")), WaveAnnouncementUI.GetSubtitle(true, 1));
        Assert.AreEqual(Loc.Format("wave.boss_with", Loc.Get("wave.wind_left")), WaveAnnouncementUI.GetSubtitle(true, -1));
    }

    [Test]
    public void TitleAndSubtitle_FollowLanguage()
    {
        try
        {
            Loc.SetLanguage(GameLanguage.English);
            Assert.AreEqual("WAVE 3", WaveAnnouncementUI.GetTitle(3));
            Assert.AreEqual("GET READY", WaveAnnouncementUI.GetSubtitle(false, 0));
            Assert.AreEqual("BOSS INCOMING - WIND >>", WaveAnnouncementUI.GetSubtitle(true, 1));

            Loc.SetLanguage(GameLanguage.Vietnamese);
            Assert.AreEqual(Loc.Resolve(Loc.Table, "wave.title", GameLanguage.Vietnamese).Replace("{0}", "3"), WaveAnnouncementUI.GetTitle(3));
            Assert.AreNotEqual("GET READY", WaveAnnouncementUI.GetSubtitle(false, 0), "Tiếng Việt không được còn chữ tiếng Anh");
        }
        finally
        {
            UnityEngine.PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }
}
