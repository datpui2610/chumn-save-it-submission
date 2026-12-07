using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ChapterRunTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");

    private bool hadBestWave;
    private int savedBestWave;
    private int gameLoads;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        GameSave.ClearAll();
        PlayerPrefs.SetInt(GameSave.Key("StarMilestone"), 100);
        ChapterRun.Clear(); RunCarryOver.Clear();
        gameLoads = 0;
        SceneManager.sceneLoaded += CountGameLoads;
    }

    [TearDown]
    public void TearDown()
    {
        SceneManager.sceneLoaded -= CountGameLoads;

        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        Time.timeScale = 1f;
        MeteorMovement.SpeedFactor = 1f;
    }

    private void CountGameLoads(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Game")
            gameLoads++;
    }

    private static WaveManager Waves => Object.FindAnyObjectByType<WaveManager>();
    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();
    private static ShopManager Shop => Object.FindAnyObjectByType<ShopManager>();

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        WaveManager waves = Waves;
        waves.StopWaves();
        waves.startingSpawnInterval = 0.05f;
        waves.minimumSpawnInterval = 0.05f;
    }

    private static ChapterCompleteScreen AttachChapters(int chapter2StartCoins = 0)
    {
        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        settings[1].startCoins = chapter2StartCoins;
        ChapterData[] chapters = { ChapterData.Create(settings[0]), ChapterData.Create(settings[1]) };

        ChapterManager manager = new GameObject("TestChapterManager").AddComponent<ChapterManager>();
        manager.Configure(chapters, Spawner, Object.FindAnyObjectByType<BackgroundManager>());

        GameObject host = Object.FindAnyObjectByType<GameManager>().gameObject;
        VictoryScreen victory = host.GetComponent<VictoryScreen>();
        if (victory == null) victory = host.AddComponent<VictoryScreen>();
        ChapterCompleteScreen complete = host.GetComponent<ChapterCompleteScreen>();
        if (complete == null) complete = host.AddComponent<ChapterCompleteScreen>();

        Waves.AttachChapters(manager, victory, complete);
        return complete;
    }

    private static IEnumerator KillAllMeteors()
    {
        float timeout = Time.realtimeSinceStartup + 15f;
        while (Spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
        {
            foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
                meteor.TakeDamage(999);

            yield return null;
        }

        Assert.AreEqual(0, Spawner.CurrentMeteorCount, "Không giết hết được thiên thạch trong 15 s");
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    private static IEnumerator FinishChapter(ChapterCompleteScreen complete, int fromWave)
    {
        Waves.StartWaves(fromWave);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => complete.IsShowing, Waves.delayBetweenWaves + 1f);
    }

    [UnityTest]
    public IEnumerator Chapter1End_ShowsComplete_AwardsOnce()
    {
        yield return LoadGame();
        ChapterCompleteScreen complete = AttachChapters();

        yield return FinishChapter(complete, 10);

        Assert.IsTrue(complete.IsShowing, "Hết Wave 10 phải hiện màn COMPLETE");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsFalse(Shop.IsShopOpen, "Không Shop, không Wave tiếp");
        Assert.IsTrue(ChapterProgress.IsCompleted(0));
        Assert.IsTrue(ChapterProgress.IsUnlocked(1));
        Assert.AreEqual(100 + StarWallet.BossWaveReward, StarWallet.Balance, "Thưởng chương + STAR qua đợt Boss 10");

        Time.timeScale = 1f;
        Waves.StopWaves();
        complete.Hide();
        yield return FinishChapter(complete, 10);
        Assert.AreEqual(100 + 2 * StarWallet.BossWaveReward, StarWallet.Balance, "Thưởng chương chỉ lần đầu, STAR qua đợt vẫn cộng");
    }

    [UnityTest]
    public IEnumerator QuitMidChapter_NoProgressNoStars()
    {
        yield return LoadGame();
        AttachChapters();

        Waves.StartWaves(10);
        yield return null;
        Object.FindAnyObjectByType<GameManager>().GameOver();

        Assert.IsFalse(ChapterProgress.IsCompleted(0));
        Assert.AreEqual(0, StarWallet.Balance);
    }

    [UnityTest]
    public IEnumerator NextChapter_TwiceLoadsOnce_SelectsNext()
    {
        yield return LoadGame();
        ChapterCompleteScreen complete = AttachChapters();
        yield return FinishChapter(complete, 10);
        gameLoads = 0;

        complete.NextChapter();
        complete.NextChapter();

        float timeout = Time.realtimeSinceStartup + 5f;
        while (SceneFader.IsBusy && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(1, ChapterRun.Selected, "NEXT CHAPTER chọn chương sau");
        Assert.AreEqual(1, gameLoads, "Bấm đúp chỉ load Game 1 lần");
        Assert.AreEqual(100 + StarWallet.BossWaveReward, StarWallet.Balance, "STAR chỉ cộng 1 lần");
    }

    [UnityTest]
    public IEnumerator CompleteScreen_BlocksPause()
    {
        yield return LoadGame();
        ChapterCompleteScreen complete = AttachChapters();
        yield return FinishChapter(complete, 10);

        PauseManager pause = Object.FindAnyObjectByType<PauseManager>();
        pause.Pause();
        Assert.IsFalse(pause.IsPaused);
        pause.HandleEscape();
        Assert.IsFalse(pause.IsPaused);
    }

    [UnityTest]
    public IEnumerator Chapter2Run_GivesCoinsAndOpensShopBeforeWave()
    {
        yield return LoadGame();
        AttachChapters(300);
        ChapterRun.Select(1);

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        Waves.BeginRun();
        yield return WaitUntilOr(() => Shop.IsShopOpen, 6f);

        Assert.IsTrue(Shop.IsShopOpen, "Chương 2: Shop mở trước Wave đầu");
        Assert.AreEqual(0, startedWave, "Chữ WAVE chưa hiện");
        Assert.AreEqual(300, CoinManager.Instance.CurrentCoins);

        Shop.ContinueGame();
        yield return WaitUntilOr(() => startedWave == 11, 3f);
        Assert.AreEqual(11, startedWave);
    }

    [UnityTest]
    public IEnumerator Chapter1Run_NoShopBeforeWave()
    {
        yield return LoadGame();
        AttachChapters(300);
        ChapterRun.Select(0);

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        Waves.BeginRun();
        yield return null;

        Assert.AreEqual(1, startedWave, "Chương 1 bắt đầu ngay");
        Assert.IsFalse(Shop.IsShopOpen);
        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins);
    }

    [UnityTest]
    public IEnumerator Restart_KeepsSelectedChapter()
    {
        yield return LoadGame();
        ChapterRun.Select(1);

        Object.FindAnyObjectByType<GameManager>().RestartGame();

        Assert.AreEqual(1, ChapterRun.Selected, "RESTART vào lại đúng chương");
        float timeout = Time.realtimeSinceStartup + 5f;
        while (SceneFader.IsBusy && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    [UnityTest]
    public IEnumerator TrialStart_NoRewards()
    {
        yield return LoadGame();
        ChapterCompleteScreen complete = AttachChapters();

        typeof(WaveManager).GetField("firstWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(Waves, 10);

        yield return FinishChapter(complete, 10);

        Assert.IsTrue(complete.IsShowing);
        Assert.IsFalse(ChapterProgress.IsCompleted(0), "Lượt thử không đánh dấu hoàn thành");
        Assert.AreEqual(0, StarWallet.Balance);
    }

    [UnityTest]
    public IEnumerator FinalChapter_VictoryAwardsReward()
    {
        yield return LoadGame();
        ChapterCompleteScreen complete = AttachChapters();
        VictoryScreen victory = Object.FindAnyObjectByType<VictoryScreen>();

        Waves.StartWaves(20);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => victory.IsShowing, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(victory.IsShowing);
        Assert.IsFalse(complete.IsShowing, "Chương cuối dùng màn thắng, không phải COMPLETE");
        Assert.IsTrue(ChapterProgress.IsCompleted(1));
        Assert.AreEqual(ChapterSettings.CreateDefaults()[1].starReward, StarWallet.Balance, "STAR qua đợt 20 cộng sau khi đóng màn thắng");
    }

    [UnityTest]
    public IEnumerator Milestones_AwardedByReportWave()
    {
        PlayerPrefs.DeleteKey(GameSave.Key("StarMilestone"));
        yield return LoadGame();

        Waves.OnWaveStarted.Invoke(10);
        Assert.AreEqual(50, StarWallet.Balance);

        Waves.OnWaveStarted.Invoke(10);
        Assert.AreEqual(50, StarWallet.Balance, "Mốc chỉ thưởng 1 lần");

        Waves.OnWaveStarted.Invoke(20);
        Assert.AreEqual(100, StarWallet.Balance);
    }
}
