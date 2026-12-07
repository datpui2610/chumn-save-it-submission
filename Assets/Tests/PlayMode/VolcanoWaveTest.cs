using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class VolcanoWaveTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");

    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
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
        ChapterRun.Clear(); RunCarryOver.Clear();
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

    private static VolcanoEruptions AttachThreeChapters()
    {
        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        foreach (ChapterSettings s in settings)
            s.startCoins = 0;

        ChapterManager manager = new GameObject("TestChapterManager").AddComponent<ChapterManager>();
        manager.Configure(settings.Select(ChapterData.Create).ToArray(), Spawner, Object.FindAnyObjectByType<BackgroundManager>());

        GameObject host = Object.FindAnyObjectByType<GameManager>().gameObject;
        VictoryScreen victory = host.GetComponent<VictoryScreen>();
        if (victory == null) victory = host.AddComponent<VictoryScreen>();
        ChapterCompleteScreen complete = host.GetComponent<ChapterCompleteScreen>();
        if (complete == null) complete = host.AddComponent<ChapterCompleteScreen>();
        Waves.AttachChapters(manager, victory, complete);

        VolcanoEruptions volcano = manager.gameObject.AddComponent<VolcanoEruptions>();
        volcano.Configure(Spawner);
        Waves.AttachVolcano(volcano);
        return volcano;
    }

    private static int NormalCount(int wave)
    {
        return WaveManager.GetMeteorCount(wave, Waves.startingMeteorCount, Waves.extraMeteorPerWave);
    }

    private static IEnumerator KillAllMeteors(float seconds = 20f)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (Spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
        {
            foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
                meteor.TakeDamage(999);

            yield return null;
        }

        Assert.AreEqual(0, Spawner.CurrentMeteorCount, "Wave treo: bộ đếm không về 0 trong " + seconds + " s");
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    [UnityTest]
    public IEnumerator Wave21_CountIncludesStones_AndClears()
    {
        yield return LoadGame();
        VolcanoEruptions volcano = AttachThreeChapters();

        Waves.StartWaves(21);
        yield return null;

        Assert.AreEqual(NormalCount(21) + 4, Waves.TotalMeteorCount, "Wave 21: 1 đợt × 4 đá cộng sẵn");

        yield return KillAllMeteors();
        Assert.AreEqual(1, volcano.EruptionsStarted);

        yield return WaitUntilOr(() => Shop.IsShopOpen, Waves.delayBetweenWaves + 1f);
        Assert.IsTrue(Shop.IsShopOpen, "Hết Wave 21 mở Shop như thường");
    }

    [UnityTest]
    public IEnumerator BossWave25_OneShotKill_StillErupts()
    {
        yield return LoadGame();
        VolcanoEruptions volcano = AttachThreeChapters();

        MeteorHealth boss = null;
        Spawner.OnBossSpawned += b => boss = b;

        Waves.StartWaves(25);
        yield return null;
        Assert.AreEqual(NormalCount(25) + 1 + 2 * 4 + 8, Waves.TotalMeteorCount, "Wave 25: thường + Boss + 2 đợt + 8 đá Boss");

        yield return WaitUntilOr(() => boss != null, 6f);
        Assert.IsNotNull(boss, "Boss phải xuất hiện");

        boss.TakeDamage(999);
        Assert.AreEqual(2, volcano.BossEruptionsDone, "Boss chết một phát vẫn phun đủ 2 đợt");

        yield return KillAllMeteors();
        yield return WaitUntilOr(() => Shop.IsShopOpen, Waves.delayBetweenWaves + 1f);
        Assert.IsTrue(Shop.IsShopOpen, "Wave Boss vẫn hết bình thường");
    }

    [UnityTest]
    public IEnumerator BossWave25_EruptsAtThresholds()
    {
        yield return LoadGame();
        VolcanoEruptions volcano = AttachThreeChapters();

        MeteorHealth boss = null;
        Spawner.OnBossSpawned += b => boss = b;
        Waves.StartWaves(25);
        yield return WaitUntilOr(() => boss != null, 6f);
        Assert.IsNotNull(boss);

        int max = boss.maxHealth;
        boss.TakeDamage(max - Mathf.FloorToInt(max * 0.6f));
        yield return null;
        Assert.AreEqual(1, volcano.BossEruptionsDone, "60% máu: 1 đợt");

        boss.TakeDamage(boss.CurrentHealth - Mathf.FloorToInt(max * 0.3f));
        yield return null;
        Assert.AreEqual(2, volcano.BossEruptionsDone, "30% máu: 2 đợt");

        boss.TakeDamage(999);
        yield return null;
        Assert.AreEqual(2, volcano.BossEruptionsDone, "Chết rồi không phun thêm");

        yield return KillAllMeteors();
    }

    [UnityTest]
    public IEnumerator GameOverDuringWarning_NoStonesAfter()
    {
        yield return LoadGame();
        VolcanoEruptions volcano = AttachThreeChapters();

        Waves.StartWaves(21);
        yield return WaitUntilOr(() => volcano.EruptionsStarted == 1, 8f);
        Assert.AreEqual(1, volcano.EruptionsStarted);

        HashSet<MeteorHealth> before = new HashSet<MeteorHealth>(Object.FindObjectsByType<MeteorHealth>());
        Object.FindAnyObjectByType<GameManager>().GameOver();

        Time.timeScale = 1f;
        yield return new WaitForSeconds(2f);

        int spawnedAfter = Object.FindObjectsByType<MeteorHealth>().Count(m => !before.Contains(m));
        Assert.AreEqual(0, spawnedAfter, "Game Over: không còn đá rơi sau đó");
    }

    [UnityTest]
    public IEnumerator Chapter2Wave_NoStones()
    {
        yield return LoadGame();
        VolcanoEruptions volcano = AttachThreeChapters();

        Waves.StartWaves(14);
        yield return null;
        Assert.AreEqual(NormalCount(14), Waves.TotalMeteorCount, "Chương 2 không có đá núi lửa");

        yield return new WaitForSeconds(3f);
        Assert.AreEqual(0, volcano.EruptionsStarted);
    }

    [UnityTest]
    public IEnumerator Chapter3_NoWind()
    {
        yield return LoadGame();
        AttachThreeChapters();

        Waves.StartWaves(21);
        yield return null;

        Assert.AreEqual(0f, Spawner.WindRatio, "Chương 3 không gió");
        Assert.AreEqual(0, Waves.CurrentWindDirection);
    }

    [UnityTest]
    public IEnumerator NoVolcanoAttached_CountUnchanged()
    {
        yield return LoadGame();
        AttachThreeChapters();
        Waves.AttachVolcano(null);

        Waves.StartWaves(21);
        yield return null;

        Assert.AreEqual(NormalCount(21), Waves.TotalMeteorCount);
    }
}
