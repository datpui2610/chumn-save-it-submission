using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class EndlessRunTest
{
    private const int FinalLastWave = 20;

    private static string BestWaveKey => GameSave.Key("BestWave");

    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        GameSave.ClearAll();
        PlayerPrefs.SetInt(GameSave.Key("StarMilestone"), 100);
        ChapterRun.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        GameSave.ClearAll();
        ChapterRun.Clear();
        Time.timeScale = 1f;
        MeteorMovement.SpeedFactor = 1f;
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

        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        ChapterData[] chapters = { ChapterData.Create(settings[0]), ChapterData.Create(settings[1]) };

        ChapterManager manager = new GameObject("TestChapterManager").AddComponent<ChapterManager>();
        manager.Configure(chapters, Spawner, Object.FindAnyObjectByType<BackgroundManager>());

        GameObject host = Object.FindAnyObjectByType<GameManager>().gameObject;
        VictoryScreen victory = host.GetComponent<VictoryScreen>();
        if (victory == null) victory = host.AddComponent<VictoryScreen>();
        ChapterCompleteScreen complete = host.GetComponent<ChapterCompleteScreen>();
        if (complete == null) complete = host.AddComponent<ChapterCompleteScreen>();

        waves.AttachChapters(manager, victory, complete);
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

    private static RunCarryOver.Snapshot Snap(int coins)
    {
        return new RunCarryOver.Snapshot { chapterIndex = 1, coins = coins, attackDamageLevel = 1, attackDamage = 1, attackSpeedLevel = 1, moveSpeedLevel = 1 };
    }

    [UnityTest]
    public IEnumerator Victory_SavesEndlessStart_AndKeepPlayingSavesCheckpoint()
    {
        yield return LoadGame();
        EndlessSave.SaveCheckpoint(29, Snap(999));
        VictoryScreen victory = Object.FindAnyObjectByType<VictoryScreen>();

        Waves.StartWaves(FinalLastWave);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => victory.IsShowing, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(victory.IsShowing);
        Assert.IsFalse(EndlessSave.HasCheckpoint, "Xong chương cuối lượt mới: bỏ điểm dừng cũ");
        Assert.IsTrue(EndlessSave.TryGetResume(FinalLastWave, out int wave, out _), "Phải lưu điểm bắt đầu vô tận");
        Assert.AreEqual(FinalLastWave + 1, wave);

        int startedWave = 0;
        Waves.OnWaveStarted += w => startedWave = w;
        victory.KeepPlaying();
        yield return WaitUntilOr(() => Shop.IsShopOpen, 3f);
        Shop.ContinueGame();
        yield return WaitUntilOr(() => startedWave == FinalLastWave + 1, 3f);

        Assert.AreEqual(FinalLastWave + 1, startedWave);
        Assert.IsTrue(EndlessSave.HasCheckpoint, "Đầu mỗi đợt vô tận lưu điểm dừng");
        Assert.AreEqual(FinalLastWave + 1, EndlessSave.GetResumeWave(FinalLastWave));
    }

    [UnityTest]
    public IEnumerator EndlessRun_ResumesCheckpointWave_WithShopAndCoins()
    {
        yield return LoadGame();
        EndlessSave.SaveStart(FinalLastWave + 1, Snap(100));
        EndlessSave.SaveCheckpoint(27, Snap(450));
        ChapterRun.SelectEndless(1);

        int startedWave = 0;
        Waves.OnWaveStarted += w => startedWave = w;

        Waves.BeginRun();
        yield return WaitUntilOr(() => Shop.IsShopOpen, 6f);

        Assert.IsTrue(Shop.IsShopOpen, "Vào lại vô tận: Shop trước đợt");
        Assert.AreEqual(0, startedWave);
        Assert.AreEqual(450, CoinManager.Instance.CurrentCoins);

        CoinManager.Instance.SetCoins(320);
        Shop.ContinueGame();
        yield return WaitUntilOr(() => startedWave == 27, 3f);

        Assert.AreEqual(27, startedWave, "Chơi tiếp đúng đợt đã dừng");
        Assert.AreEqual(27, Waves.CurrentWave);
        Assert.IsTrue(EndlessSave.TryGetResume(FinalLastWave, out int wave, out RunCarryOver.Snapshot snapshot));
        Assert.AreEqual(27, wave);
        Assert.AreEqual(320, snapshot.coins, "Điểm dừng lưu coin sau khi mua đồ");
    }

    [UnityTest]
    public IEnumerator EndlessRun_WithoutSave_StartsAfterFinalChapter()
    {
        yield return LoadGame();
        ChapterRun.SelectEndless(1);

        int startedWave = 0;
        Waves.OnWaveStarted += w => startedWave = w;

        Waves.BeginRun();
        yield return WaitUntilOr(() => startedWave > 0, 3f);

        Assert.AreEqual(FinalLastWave + 1, startedWave);
        Assert.IsFalse(Shop.IsShopOpen);
    }

    [UnityTest]
    public IEnumerator GameOverInEndless_ClearsCheckpoint_ButNotInsideChapters()
    {
        yield return LoadGame();
        EndlessSave.SaveStart(FinalLastWave + 1, Snap(100));
        EndlessSave.SaveCheckpoint(27, Snap(450));
        GameManager game = Object.FindAnyObjectByType<GameManager>();

        Waves.StartWaves(5);
        yield return null;
        game.GameOver();
        Assert.IsTrue(EndlessSave.HasCheckpoint, "Chết trong chương không đụng điểm dừng vô tận");

        yield return LoadGame();
        game = Object.FindAnyObjectByType<GameManager>();
        Waves.StartWaves(27);
        yield return null;
        game.GameOver();

        Assert.IsFalse(EndlessSave.HasCheckpoint, "Chết ở vô tận: xóa điểm dừng");
        Assert.AreEqual(FinalLastWave + 1, EndlessSave.GetResumeWave(FinalLastWave), "Lần sau về đợt đầu vô tận");
    }
}
