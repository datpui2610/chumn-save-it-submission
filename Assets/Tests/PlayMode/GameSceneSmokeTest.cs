using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GameSceneSmokeTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const float Tolerance = 0.0001f;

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
    }

    [UnityTest]
    public IEnumerator GameScene_ConfigMatchesTable_AndWave1Starts()
    {
        SceneManager.LoadScene("Game");
        yield return null;

        WaveManager wave = Object.FindFirstObjectByType<WaveManager>();
        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>();
        DifficultyManager difficulty = Object.FindFirstObjectByType<DifficultyManager>();
        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>();
        WaveUI waveUI = Object.FindFirstObjectByType<WaveUI>();

        Assert.IsNotNull(wave, "Scene thiếu WaveManager");
        Assert.IsNotNull(spawner, "Scene thiếu MeteorSpawner");
        Assert.IsNotNull(difficulty, "Scene thiếu DifficultyManager");
        Assert.IsNotNull(planet, "Scene thiếu PlanetHealth");
        Assert.IsNotNull(waveUI, "Scene thiếu WaveUI");

        Assert.IsNotNull(waveUI.waveText, "WaveUI chưa gán Wave Text");
        Assert.IsNotNull(waveUI.meteorText, "WaveUI chưa gán Meteor Text");

        Assert.AreEqual(5, wave.startingMeteorCount, "startingMeteorCount");
        Assert.AreEqual(1, wave.extraMeteorPerWave, "extraMeteorPerWave");
        Assert.AreEqual(1.5f, wave.startingSpawnInterval, Tolerance, "startingSpawnInterval");
        Assert.AreEqual(0.08f, wave.intervalDecreasePerWave, Tolerance, "intervalDecreasePerWave");
        Assert.AreEqual(0.5f, wave.minimumSpawnInterval, Tolerance, "minimumSpawnInterval");
        Assert.AreEqual(2f, wave.delayBetweenWaves, Tolerance, "delayBetweenWaves");
        Assert.AreEqual(5, wave.BossWaveInterval, "BossWaveInterval");

        Assert.AreEqual(1, wave.FirstWave, "Wave bắt đầu trong scene phải là 1");

        Assert.AreEqual(0.08f, difficulty.healthIncreasePerWave, Tolerance, "healthIncreasePerWave");
        Assert.AreEqual(2.5f, difficulty.maxHealthMultiplier, Tolerance, "maxHealthMultiplier");
        Assert.AreEqual(5, difficulty.extraDamageEveryWaves, "extraDamageEveryWaves");
        Assert.AreEqual(2, difficulty.maxExtraDamage, "maxExtraDamage");
        Assert.AreEqual(0.02f, difficulty.speedIncreasePerWave, Tolerance, "speedIncreasePerWave");
        Assert.AreEqual(1.5f, difficulty.maxSpeedMultiplier, Tolerance, "maxSpeedMultiplier");

        Assert.AreEqual(100, planet.MaxHealth, "Planet MaxHealth");

        Assert.IsTrue(spawner.CanSpawnBoss, "Chưa gán Boss Meteor Prefab");
        MeteorType bossType = spawner.BossMeteorPrefab.GetComponent<MeteorType>();
        Assert.IsNotNull(bossType, "Prefab Boss thiếu MeteorType");
        Assert.AreEqual(MeteorType.Type.Boss, bossType.meteorType, "Prefab Boss sai loại");

        Assert.AreEqual(1.5f, wave.WaveStartDelay, Tolerance, "waveStartDelay");

        yield return new WaitForSeconds(1f);
        Assert.AreEqual(
            0,
            Object.FindObjectsByType<MeteorHealth>(FindObjectsSortMode.None).Length,
            "Chữ WAVE 1 còn đang hiện thì chưa được rơi meteor");

        yield return new WaitForSeconds(3f);

        Assert.AreEqual(1, wave.CurrentWave, "CurrentWave");
        Assert.AreEqual(5, wave.TotalMeteorCount, "Wave 1 phải có 5 meteor");
        StringAssert.IsMatch(@"^\d+ / \d+$", waveUI.meteorText.text, "Bộ đếm Meteor trên HUD chưa được WaveUI cập nhật");
        Assert.GreaterOrEqual(
            Object.FindObjectsByType<MeteorHealth>(FindObjectsSortMode.None).Length,
            1,
            "Sau 4 giây phải có meteor xuất hiện");
    }
}
