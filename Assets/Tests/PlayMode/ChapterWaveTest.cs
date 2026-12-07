using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ChapterWaveTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const float Tolerance = 0.001f;

    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        Time.timeScale = 1f;
        MeteorMovement.SpeedFactor = 1f;
    }

    private static WaveManager Waves => Object.FindAnyObjectByType<WaveManager>();
    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();
    private static BackgroundManager Background => Object.FindAnyObjectByType<BackgroundManager>();

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        Waves.StopWaves();
    }

    private static ChapterManager AttachDefaultChapters(ChapterCard card = null)
    {
        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        settings[1].startCoins = 0;
        ChapterData[] chapters = { ChapterData.Create(settings[0]), ChapterData.Create(settings[1]) };

        ChapterManager manager = new GameObject("TestChapterManager").AddComponent<ChapterManager>();
        manager.Configure(chapters, Spawner, Background, card);
        Waves.AttachChapters(manager);
        return manager;
    }

    private static TMP_Text Subtitle()
    {
        WaveAnnouncementUI ui = Object.FindAnyObjectByType<WaveAnnouncementUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(ui, "Scene thiếu WaveAnnouncementUI");
        Transform subtitle = ui.announcementText.transform.Find("WaveSubtitle");
        Assert.IsNotNull(subtitle, "Thiếu dòng phụ WaveSubtitle — chạy Tools > Chumn UI > Style HUD");
        return subtitle.GetComponent<TMP_Text>();
    }

    [UnityTest]
    public IEnumerator ChapterIndexHelpers()
    {
        yield return LoadGame();
        ChapterManager chapters = AttachDefaultChapters();

        Assert.AreEqual(1, chapters.GetChapter(0).Settings.chapterNumber);
        Assert.IsNull(chapters.GetChapter(2));
        Assert.IsNull(chapters.GetChapter(-1));
        Assert.AreEqual(0, chapters.IndexOfWave(10));
        Assert.AreEqual(1, chapters.IndexOfWave(11));
        Assert.AreEqual(1, chapters.IndexOfWave(99), "Quá chương cuối giữ chương cuối");
        Assert.AreEqual(1, chapters.FinalChapterIndex);
    }

    [UnityTest]
    public IEnumerator Chapter2Wave_HasWind()
    {
        yield return LoadGame();
        ChapterManager chapters = AttachDefaultChapters();

        Waves.StartWaves(11);
        yield return null;

        Assert.AreEqual(11, Waves.CurrentWave);
        Assert.AreEqual(2, chapters.CurrentChapter.Settings.chapterNumber, "Wave 11 thuộc chương 2");
        Assert.That(chapters.WindDirection, Is.EqualTo(-1).Or.EqualTo(1), "Chương 2 phải có gió trái hoặc phải");
        Assert.AreEqual(chapters.WindDirection, Waves.CurrentWindDirection);
        Assert.AreEqual(Mathf.Tan(10f * Mathf.Deg2Rad), Mathf.Abs(Spawner.WindRatio), Tolerance, "Wave 11: gió 10 độ");
        Assert.AreEqual(Mathf.Sign(chapters.WindDirection), Mathf.Sign(Spawner.WindRatio), "Tỉ lệ gió cùng chiều với hướng gió");
        StringAssert.Contains(Loc.Get("wave.wind_right").Trim('>', ' '), Subtitle().text, "Chữ WAVE 11 phải báo gió");
    }

    [UnityTest]
    public IEnumerator Chapter1Wave_NoWind()
    {
        yield return LoadGame();
        ChapterManager chapters = AttachDefaultChapters();

        Waves.StartWaves(1);
        yield return null;

        Assert.AreEqual(1, chapters.CurrentChapter.Settings.chapterNumber);
        Assert.AreEqual(0, chapters.WindDirection, "Chương 1 không có gió");
        Assert.AreEqual(0f, Spawner.WindRatio);
        Assert.AreEqual(Loc.Get("wave.ready"), Subtitle().text);
    }

    [UnityTest]
    public IEnumerator BeyondFinalChapter_KeepsMaxWind()
    {
        yield return LoadGame();
        ChapterManager chapters = AttachDefaultChapters();

        Waves.StartWaves(21);
        yield return null;

        Assert.AreEqual(2, chapters.CurrentChapter.Settings.chapterNumber, "Chơi quá Wave cuối thì giữ chương cuối");
        Assert.AreEqual(Mathf.Tan(25f * Mathf.Deg2Rad), Mathf.Abs(Spawner.WindRatio), Tolerance, "Quá Wave 20: giữ gió 25 độ");
    }

    private static IEnumerator WaitForFirstMeteor(System.Action<MeteorHealth> found)
    {
        MeteorHealth meteor = null;
        float timeout = Time.realtimeSinceStartup + 6f;
        while ((meteor = Object.FindAnyObjectByType<MeteorHealth>()) == null && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.IsNotNull(meteor, "Wave phải sinh thiên thạch trong 6 s");
        found(meteor);
    }

    [UnityTest]
    public IEnumerator StartAtChapter2_AppliesLookAtOnce()
    {
        yield return LoadGame();
        AttachDefaultChapters();
        ChapterSettings atmosphere = ChapterSettings.CreateDefaults()[1];

        Waves.StartWaves(11);
        yield return null;

        Assert.AreEqual(atmosphere.backgroundTint, Background.Background.color, "Nền phải tô màu chương 2 ngay");

        MeteorHealth meteor = null;
        yield return WaitForFirstMeteor(m => meteor = m);

        Assert.AreEqual(atmosphere.meteorTint, meteor.GetComponent<SpriteRenderer>().color, "Thiên thạch chương 2 màu cam lửa");
        Assert.IsNotNull(meteor.GetComponent<PixelEmberTrail>(), "Thiên thạch chương 2 phải có vệt lửa");
    }

    [UnityTest]
    public IEnumerator Chapter1_LooksUnchanged()
    {
        yield return LoadGame();
        AttachDefaultChapters();

        Waves.StartWaves(1);
        yield return null;

        Assert.AreEqual(BackgroundManager.DefaultTint, Background.Background.color, "Chương 1 giữ màu nền cũ");

        MeteorHealth meteor = null;
        yield return WaitForFirstMeteor(m => meteor = m);

        Assert.AreEqual(Color.white, meteor.GetComponent<SpriteRenderer>().color, "Chương 1 thiên thạch giữ màu gốc");
        Assert.IsNull(meteor.GetComponent<PixelEmberTrail>(), "Chương 1 không có vệt lửa");
    }

    [UnityTest]
    public IEnumerator FadeTo_EndsOnTargetTint()
    {
        yield return LoadGame();

        Sprite before = Background.Background.sprite;
        yield return Background.FadeTo(null, Color.red, 0.2f);

        Assert.AreEqual(Color.red, Background.Background.color, "Đổi dần xong phải đúng màu đích");
        Assert.AreEqual(before, Background.Background.sprite, "Không có ảnh mới thì giữ ảnh nền cũ");
    }

    private static ChapterCard CreateCard()
    {
        Canvas canvas = Object.FindAnyObjectByType<PlanetHealthUI>().GetComponentInParent<Canvas>();
        GameObject root = new GameObject("TestChapterCard", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(canvas.transform, false);

        TMP_Text NewText(string name)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(root.transform, false);
            return child.AddComponent<TextMeshProUGUI>();
        }

        TMP_Text number = NewText("Number");
        TMP_Text title = NewText("Title");
        TMP_Text story = NewText("Story");

        ChapterCard card = root.AddComponent<ChapterCard>();
        card.Configure(root.GetComponent<CanvasGroup>(), number, title, story);
        return card;
    }

    private static TMP_Text CardText(ChapterCard card, string name)
    {
        return card.transform.Find(name).GetComponent<TMP_Text>();
    }

    [UnityTest]
    public IEnumerator Chapter2_ShowsCardBeforeWave11()
    {
        yield return LoadGame();
        ChapterCard card = CreateCard();
        AttachDefaultChapters(card);
        CanvasGroup group = card.GetComponent<CanvasGroup>();

        int startedWave = 0;
        float startedAt = -1f;
        Waves.OnWaveStarted += wave => { startedWave = wave; startedAt = Time.time; };

        float begin = Time.time;
        Waves.StartWaves(11);

        yield return new WaitForSeconds(0.5f);
        Assert.Greater(group.alpha, 0.9f, "0.5 s: màn chuyển chương phải đang hiện");
        Assert.IsTrue(card.IsPlaying);
        Assert.AreEqual(Loc.Format("chapter.number", 2), CardText(card, "Number").text);
        Assert.AreEqual(Loc.Get("chapter.2.title"), CardText(card, "Title").text, "Tên chương theo ngôn ngữ đang chọn");
        Assert.AreEqual(Loc.Get("chapter.2.story"), CardText(card, "Story").text);
        Assert.AreEqual(0, startedWave, "Chữ WAVE 11 chỉ hiện sau màn chuyển chương");
        Assert.IsFalse(group.blocksRaycasts, "Màn chuyển chương không được chặn chuột");

        yield return new WaitForSeconds(1.9f);
        Assert.Greater(group.alpha, 0.9f, "2.4 s: vẫn đang giữ");

        float timeout = Time.realtimeSinceStartup + 5f;
        while (startedWave == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(11, startedWave, "Hết màn chuyển chương phải tới Wave 11");
        Assert.GreaterOrEqual(startedAt - begin, 2.9f, "Wave 11 bắt đầu sau khi màn chuyển chương chạy đủ 3 s");
        Assert.AreEqual(ChapterSettings.CreateDefaults()[1].backgroundTint, Background.Background.color, "Nền đã đổi sang chương 2");
        Assert.IsFalse(card.IsPlaying);
        Assert.AreEqual(0f, group.alpha, 0.001f, "Xong thì màn chuyển chương ẩn hẳn");
    }

    [UnityTest]
    public IEnumerator FreshRunAtChapter3_TransitionStartsFromChapter2Look()
    {
        yield return LoadGame();
        ChapterCard card = CreateCard();

        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        foreach (ChapterSettings chapter in settings)
            chapter.startCoins = 0;

        ChapterManager manager = new GameObject("TestChapterManager").AddComponent<ChapterManager>();
        manager.Configure(System.Array.ConvertAll(settings, ChapterData.Create), Spawner, Background, card);
        Waves.AttachChapters(manager);

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        Waves.StartWaves(settings[2].firstWave);
        yield return null;

        Assert.IsTrue(card.IsPlaying, "Vào đầu chương 3 phải có màn chuyển chương");
        Assert.AreEqual(settings[1].backgroundTint, Background.Background.color, "Lúc chữ CHAPTER 3 hiện, nền phải là chương 2 (chương vừa xong)");

        float timeout = Time.realtimeSinceStartup + 6f;
        while (startedWave == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(settings[2].firstWave, startedWave, "Hết màn chuyển chương phải tới Wave đầu chương 3");
        Assert.AreEqual(settings[2].backgroundTint, Background.Background.color, "Hết màn chuyển: nền chương 3");
    }

    [UnityTest]
    public IEnumerator ChapterCard_HidesWaveHud_UntilNewWave()
    {
        yield return LoadGame();
        ChapterCard card = CreateCard();
        AttachDefaultChapters(card);

        WaveUI ui = Object.FindAnyObjectByType<WaveUI>();
        Assert.IsNotNull(ui, "Scene thiếu WaveUI");

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;
        Waves.StartWaves(11);

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(card.IsPlaying);
        CanvasGroup hud = ui.waveText.transform.parent.GetComponent<CanvasGroup>();
        Assert.IsNotNull(hud, "WaveHUD phải có CanvasGroup để ẩn");
        Assert.AreEqual(0f, hud.alpha, 0.01f, "Đang chuyển chương → ẩn chữ WAVE + bộ đếm cũ");

        float timeout = Time.realtimeSinceStartup + 6f;
        while (startedWave == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;
        yield return null;

        Assert.AreEqual(11, startedWave);
        Assert.AreEqual(1f, hud.alpha, 0.01f, "Wave mới bắt đầu → hiện lại");
    }

    [UnityTest]
    public IEnumerator Pause_FreezesCard()
    {
        yield return LoadGame();
        ChapterCard card = CreateCard();
        AttachDefaultChapters(card);
        CanvasGroup group = card.GetComponent<CanvasGroup>();

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        Waves.StartWaves(11);
        yield return new WaitForSeconds(1f);

        Time.timeScale = 0f;
        Color pausedColor = Background.Background.color;
        yield return new WaitForSecondsRealtime(1f);

        Assert.AreEqual(0, startedWave, "Đang Pause thì chưa được tới Wave 11");
        Assert.IsTrue(card.IsPlaying, "Đang Pause thì màn chuyển chương vẫn chờ");
        Assert.Greater(group.alpha, 0.9f);
        Assert.AreEqual(pausedColor, Background.Background.color, "Đang Pause thì nền đứng yên");

        Time.timeScale = 1f;
        float timeout = Time.realtimeSinceStartup + 4f;
        while (startedWave == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(11, startedWave, "Chơi tiếp thì màn chuyển chương chạy nốt rồi tới Wave 11");
    }

    [UnityTest]
    public IEnumerator Wave1_NoCard()
    {
        yield return LoadGame();
        ChapterCard card = CreateCard();
        AttachDefaultChapters(card);

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        Waves.StartWaves(1);
        Assert.AreEqual(1, startedWave, "Chương 1 bắt đầu ngay, không có màn chuyển");
        Assert.IsFalse(card.IsPlaying);

        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(card.IsPlaying);
        Assert.AreEqual(0f, card.GetComponent<CanvasGroup>().alpha, 0.001f);
    }

    [UnityTest]
    public IEnumerator NoChapterManager_GameUnchanged()
    {
        yield return LoadGame();

        Waves.AttachChapters(null);
        Waves.StartWaves(11);
        yield return null;

        Assert.AreEqual(11, Waves.CurrentWave);
        Assert.AreEqual(0, Waves.CurrentWindDirection);
        Assert.AreEqual(0f, Spawner.WindRatio);
        Assert.AreEqual(Loc.Get("wave.ready"), Subtitle().text);
    }

    [UnityTest]
    public IEnumerator TrialStart_DoesNotChangeBestWave()
    {
        yield return LoadGame();
        System.Reflection.FieldInfo firstWave = typeof(WaveManager).GetField("firstWave",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.IsNotNull(firstWave, "WaveManager thiếu field firstWave");

        PlayerPrefs.SetInt(BestWaveKey, 3);

        firstWave.SetValue(Waves, 20);
        Waves.OnWaveStarted.Invoke(25);
        Assert.AreEqual(3, PlayerPrefs.GetInt(BestWaveKey), "Lượt thử bắt đầu ở Wave 20 không được ghi BEST");

        firstWave.SetValue(Waves, 1);
        Waves.OnWaveStarted.Invoke(25);
        Assert.AreEqual(25, PlayerPrefs.GetInt(BestWaveKey), "Lượt thật vẫn ghi BEST");
    }
}
