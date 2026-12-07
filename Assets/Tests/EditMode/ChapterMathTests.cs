using NUnit.Framework;
using UnityEngine;

public class ChapterMathTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void GetChapterIndex_FollowsLastWaves()
    {
        int[] lastWaves = { 10, 20 };

        Assert.AreEqual(0, ChapterManager.GetChapterIndex(1, lastWaves));
        Assert.AreEqual(0, ChapterManager.GetChapterIndex(10, lastWaves));
        Assert.AreEqual(1, ChapterManager.GetChapterIndex(11, lastWaves));
        Assert.AreEqual(1, ChapterManager.GetChapterIndex(20, lastWaves));
        Assert.AreEqual(1, ChapterManager.GetChapterIndex(21, lastWaves));
        Assert.AreEqual(1, ChapterManager.GetChapterIndex(99, lastWaves));
    }

    [Test]
    public void IsChapterStart_OnlyFirstWaveOfLaterChapters()
    {
        int[] firstWaves = { 1, 11 };

        Assert.IsTrue(ChapterManager.IsChapterStart(11, firstWaves));
        Assert.IsFalse(ChapterManager.IsChapterStart(1, firstWaves), "Chương 1 bắt đầu ngay, không có màn chuyển");
        Assert.IsFalse(ChapterManager.IsChapterStart(10, firstWaves));
        Assert.IsFalse(ChapterManager.IsChapterStart(12, firstWaves));
    }

    [Test]
    public void IsVictoryWave_OnlyFinalLastWave()
    {
        Assert.IsTrue(ChapterManager.IsVictoryWave(20, 20));
        Assert.IsFalse(ChapterManager.IsVictoryWave(19, 20));
        Assert.IsFalse(ChapterManager.IsVictoryWave(21, 20));
    }

    [Test]
    public void GetWindAngle_RisesEvenlyThenHolds()
    {
        Assert.AreEqual(10f, ChapterManager.GetWindAngle(11, 11, 20, 10f, 25f), Tolerance);
        Assert.AreEqual(25f, ChapterManager.GetWindAngle(20, 11, 20, 10f, 25f), Tolerance);
        Assert.AreEqual(16.667f, ChapterManager.GetWindAngle(15, 11, 20, 10f, 25f), 0.01f);
        Assert.AreEqual(25f, ChapterManager.GetWindAngle(25, 11, 20, 10f, 25f), Tolerance);
        Assert.AreEqual(25f, ChapterManager.GetWindAngle(11, 11, 11, 10f, 25f), Tolerance);
    }

    [Test]
    public void GetWindRatio_TangentWithDirection()
    {
        Assert.AreEqual(0f, ChapterManager.GetWindRatio(0f, 1), Tolerance);
        Assert.AreEqual(0.4663f, ChapterManager.GetWindRatio(25f, 1), Tolerance);
        Assert.AreEqual(-0.4663f, ChapterManager.GetWindRatio(25f, -1), Tolerance);
        Assert.AreEqual(0f, ChapterManager.GetWindRatio(25f, 0), Tolerance);
    }

    [Test]
    public void GetSpawnX_LandsOnChosenX()
    {
        const float spawnY = 12f;
        const float impactY = -9.3f;

        foreach (float ratio in new[] { 0f, 0.4663f, -0.4663f })
        {
            foreach (float landingX in new[] { -14f, 0f, 14f })
            {
                float spawnX = MeteorSpawner.GetSpawnX(landingX, ratio, spawnY, impactY);

                Assert.AreEqual(landingX, spawnX + ratio * (spawnY - impactY), Tolerance, "ratio " + ratio + ", landingX " + landingX);

                if (ratio == 0f)
                    Assert.AreEqual(landingX, spawnX, Tolerance, "Không gió thì sinh ngay trên chỗ chạm");
            }
        }
    }

    [Test]
    public void GetCardAlpha_FadesInHoldsFadesOut()
    {
        Assert.AreEqual(0f, ChapterCard.GetCardAlpha(0f), Tolerance);
        Assert.AreEqual(0.5f, ChapterCard.GetCardAlpha(0.2f), 0.01f);
        Assert.AreEqual(1f, ChapterCard.GetCardAlpha(0.4f), Tolerance);
        Assert.AreEqual(1f, ChapterCard.GetCardAlpha(1.5f), Tolerance);
        Assert.AreEqual(1f, ChapterCard.GetCardAlpha(2.6f), Tolerance);
        Assert.AreEqual(0.5f, ChapterCard.GetCardAlpha(2.8f), 0.01f);
        Assert.AreEqual(0f, ChapterCard.GetCardAlpha(3f), Tolerance);
        Assert.AreEqual(0f, ChapterCard.GetCardAlpha(-1f), Tolerance);
        Assert.AreEqual(0f, ChapterCard.GetCardAlpha(4f), Tolerance);
        Assert.AreEqual(3f, ChapterCard.Duration, Tolerance);
        Assert.AreEqual(Loc.Format("chapter.number", 2), ChapterCard.FormatNumber(2));
    }

    [Test]
    public void ShouldShow_OnceAtFinalWave()
    {
        Assert.IsTrue(VictoryScreen.ShouldShow(20, 20, false));
        Assert.IsFalse(VictoryScreen.ShouldShow(20, 20, true), "Đã thắng lượt này rồi thì không hiện lại");
        Assert.IsFalse(VictoryScreen.ShouldShow(19, 20, false));
        Assert.IsFalse(VictoryScreen.ShouldShow(21, 20, false));
    }

    [Test]
    public void Defaults_MatchSpec()
    {
        ChapterSettings[] chapters = ChapterSettings.CreateDefaults();

        Assert.AreEqual(3, chapters.Length);

        ChapterSettings belt = chapters[0];
        Assert.AreEqual(1, belt.chapterNumber);
        Assert.AreEqual("ASTEROID BELT", belt.title);
        Assert.AreEqual(1, belt.firstWave);
        Assert.AreEqual(10, belt.lastWave);
        Assert.IsFalse(belt.windEnabled);
        Assert.IsFalse(belt.fireTrail);
        Assert.AreEqual(Color.white, belt.meteorTint);
        Assert.AreEqual(Color.white, belt.bossTint);
        Assert.AreEqual(BackgroundManager.DefaultTint, belt.backgroundTint);

        ChapterSettings atmosphere = chapters[1];
        Assert.AreEqual(2, atmosphere.chapterNumber);
        Assert.AreEqual("ATMOSPHERE", atmosphere.title);
        Assert.AreEqual(11, atmosphere.firstWave);
        Assert.AreEqual(20, atmosphere.lastWave);
        Assert.AreEqual("The ship dives into a new planet's atmosphere. Hold on!", atmosphere.storyLine);
        Assert.IsTrue(atmosphere.windEnabled);
        Assert.AreEqual(10f, atmosphere.windStartAngle, Tolerance);
        Assert.AreEqual(25f, atmosphere.windEndAngle, Tolerance);
        Assert.IsTrue(atmosphere.fireTrail);
        Assert.AreEqual(new Color(1f, 0.72f, 0.5f, 1f), atmosphere.meteorTint);
        Assert.AreEqual(new Color(1f, 0.55f, 0.4f, 1f), atmosphere.bossTint);
        Assert.AreEqual(new Color(0.85f, 0.5f, 0.42f, 1f), atmosphere.backgroundTint);
        Assert.AreEqual("THEY MADE IT!", atmosphere.victoryTitle);
        Assert.AreEqual("The evacuation ship is safe", atmosphere.victorySubtitle);

        ChapterSettings landing = chapters[2];
        Assert.AreEqual(3, landing.chapterNumber);
        Assert.AreEqual("LANDING", landing.title);
        Assert.AreEqual("Touchdown on a new planet. Hold out until everyone is off the ship!", landing.storyLine);
        Assert.AreEqual(21, landing.firstWave);
        Assert.AreEqual(30, landing.lastWave);
        Assert.IsFalse(landing.windEnabled, "Chương 3 không gió");
        Assert.IsTrue(landing.volcanoEnabled);
        Assert.AreEqual(1, landing.eruptionsAtStart);
        Assert.AreEqual(3, landing.eruptionsAtEnd);
        Assert.AreEqual(4, landing.stonesPerEruption);
        Assert.IsTrue(landing.fireTrail);
        Assert.AreEqual(new Color(0.55f, 0.32f, 0.3f, 1f), landing.backgroundTint);
        Assert.AreEqual(new Color(0.75f, 0.55f, 0.5f, 1f), landing.meteorTint);
        Assert.AreEqual(new Color(0.85f, 0.4f, 0.3f, 1f), landing.bossTint);
        Assert.AreEqual("THEY MADE IT!", landing.victoryTitle);
        Assert.AreEqual("The evacuation ship is safe", landing.victorySubtitle);
        Assert.IsFalse(belt.volcanoEnabled);
        Assert.IsFalse(atmosphere.volcanoEnabled);
    }

    [Test]
    public void FormatReward_ShowsStarsOnlyWhenEarned()
    {
        Assert.AreEqual("", ChapterCompleteScreen.FormatReward(0));
        Assert.AreEqual(Loc.Format("complete.reward", 100), ChapterCompleteScreen.FormatReward(100));
    }

    [Test]
    public void Defaults_StartCoinsAndReward()
    {
        ChapterSettings[] chapters = ChapterSettings.CreateDefaults();

        Assert.AreEqual(0, chapters[0].startCoins);
        Assert.AreEqual(0, chapters[1].startCoins, "2026-11-28: bỏ coin khởi đầu (trước 300)");
        Assert.AreEqual(100, chapters[0].starReward);
        Assert.AreEqual(150, chapters[1].starReward, "2026-12-07: trước 100");
        Assert.AreEqual(0, chapters[2].startCoins, "2026-11-28: bỏ coin khởi đầu (trước 600)");
        Assert.AreEqual(200, chapters[2].starReward, "2026-12-07: trước 100");
        foreach (ChapterSettings chapter in chapters)
            Assert.AreEqual(4, chapter.schemaVersion);
    }

    [Test]
    public void ChapterSettings_FieldInitializers()
    {
        var settings = new ChapterSettings();

        Assert.AreEqual(0, settings.startCoins);
        Assert.AreEqual(100, settings.starReward);
        Assert.AreEqual(1, settings.schemaVersion);
        Assert.IsFalse(settings.volcanoEnabled);
        Assert.AreEqual(1, settings.eruptionsAtStart);
        Assert.AreEqual(3, settings.eruptionsAtEnd);
        Assert.AreEqual(4, settings.stonesPerEruption);
    }

    [Test]
    public void Defaults_ChaptersAreContiguous()
    {
        ChapterSettings[] chapters = ChapterSettings.CreateDefaults();

        Assert.AreEqual(1, chapters[0].firstWave);
        for (int i = 1; i < chapters.Length; i++)
        {
            Assert.AreEqual(chapters[i - 1].lastWave + 1, chapters[i].firstWave, "Chương " + (i + 1) + " phải nối tiếp chương trước");
        }
    }

    [Test]
    public void Defaults_TextsUseOnlyOrbitronGlyphs()
    {
        const string allowedMarks = " <>-/:+!'.";

        foreach (ChapterSettings chapter in ChapterSettings.CreateDefaults())
        {
            foreach (string text in new[] { chapter.title, chapter.storyLine, chapter.victoryTitle, chapter.victorySubtitle })
            {
                Assert.IsNotNull(text, "Chương " + chapter.chapterNumber + ": chữ không được null");
                foreach (char c in text)
                {
                    bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || allowedMarks.IndexOf(c) >= 0;
                    Assert.IsTrue(ok, "Chương " + chapter.chapterNumber + ": ký tự '" + c + "' không có trong Orbitron (" + text + ")");
                }
            }
        }
    }
}
