using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class VictoryFlowTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");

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

    private static VictoryScreen AttachChaptersAndVictory()
    {
        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        ChapterData[] chapters = { ChapterData.Create(settings[0]), ChapterData.Create(settings[1]) };

        ChapterManager manager = new GameObject("TestChapterManager").AddComponent<ChapterManager>();
        manager.Configure(chapters, Spawner, Object.FindAnyObjectByType<BackgroundManager>());

        GameObject host = Object.FindAnyObjectByType<GameManager>().gameObject;
        VictoryScreen victory = host.GetComponent<VictoryScreen>();
        if (victory == null)
            victory = host.AddComponent<VictoryScreen>();

        Waves.AttachChapters(manager, victory);
        return victory;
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

    private static IEnumerator PlayFinalWave(VictoryScreen victory)
    {
        Waves.StartWaves(20);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => victory.IsShowing, Waves.delayBetweenWaves + 1f);
    }

    [UnityTest]
    public IEnumerator FinalWave_ShowsVictoryInsteadOfShop()
    {
        yield return LoadGame();
        VictoryScreen victory = AttachChaptersAndVictory();

        yield return PlayFinalWave(victory);

        Assert.IsTrue(victory.IsShowing, "Hết Wave 20 phải hiện màn thắng");
        Assert.AreEqual(0f, Time.timeScale, "Màn thắng dừng game");
        Assert.IsFalse(Shop.IsShopOpen, "Màn thắng hiện trước, Shop chưa mở");
    }

    [UnityTest]
    public IEnumerator KeepPlaying_OpensShopThenWave21WithMaxWind()
    {
        yield return LoadGame();
        VictoryScreen victory = AttachChaptersAndVictory();
        yield return PlayFinalWave(victory);
        Assert.IsTrue(victory.IsShowing);

        victory.KeepPlaying();
        yield return null;
        yield return null;

        Assert.IsFalse(victory.IsShowing);
        Assert.IsTrue(Shop.IsShopOpen, "KEEP PLAYING → mở Shop như mọi Wave");

        Shop.ContinueGame();
        yield return WaitUntilOr(() => Waves.CurrentWave == 21, 2f);

        Assert.AreEqual(21, Waves.CurrentWave, "Chơi tiếp sang Wave 21");
        Assert.AreEqual(Mathf.Tan(25f * Mathf.Deg2Rad), Mathf.Abs(Spawner.WindRatio), 0.001f, "Quá chương cuối giữ gió 25 độ");
    }

    [UnityTest]
    public IEnumerator Victory_OnlyOncePerRun()
    {
        yield return LoadGame();
        VictoryScreen victory = AttachChaptersAndVictory();
        yield return PlayFinalWave(victory);

        victory.KeepPlaying();
        yield return null;
        Shop.ContinueGame();
        yield return WaitUntilOr(() => Waves.CurrentWave == 21, 2f);

        yield return KillAllMeteors();
        yield return WaitUntilOr(() => Shop.IsShopOpen || victory.IsShowing, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(Shop.IsShopOpen, "Hết Wave 21 mở Shop");
        Assert.IsFalse(victory.IsShowing, "Màn thắng chỉ hiện 1 lần mỗi lượt");
    }

    [UnityTest]
    public IEnumerator Victory_BlocksPause()
    {
        yield return LoadGame();
        VictoryScreen victory = AttachChaptersAndVictory();
        yield return PlayFinalWave(victory);
        Assert.IsTrue(victory.IsShowing);

        PauseManager pause = Object.FindAnyObjectByType<PauseManager>();
        Assert.IsNotNull(pause, "Scene thiếu PauseManager");

        pause.Pause();
        Assert.IsFalse(pause.IsPaused, "Nút II không mở Pause khi đang có màn thắng");

        pause.HandleEscape();
        Assert.IsFalse(pause.IsPaused, "Esc không mở Pause khi đang có màn thắng");
        Assert.IsTrue(victory.IsShowing);
    }

    [UnityTest]
    public IEnumerator NonFinalWave_ShopAsBefore()
    {
        yield return LoadGame();
        VictoryScreen victory = AttachChaptersAndVictory();

        Waves.StartWaves(19);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => Shop.IsShopOpen || victory.IsShowing, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(Shop.IsShopOpen, "Wave 19 xong mở Shop như cũ");
        Assert.IsFalse(victory.IsShowing);
    }
}
