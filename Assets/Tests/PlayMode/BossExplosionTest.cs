using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BossExplosionTest
{
    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    [UnityTest]
    public IEnumerator BossDeath_EightNormalSizeExplosions()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        Assert.IsNotNull(spawner.BossMeteorPrefab, "Thiếu prefab Boss");

        GameObject boss = Object.Instantiate(spawner.BossMeteorPrefab, new Vector3(0f, 8f, 0f), Quaternion.identity);
        MeteorHealth health = boss.GetComponent<MeteorHealth>();
        GameObject prefab = health.explosionPrefab;
        Assert.IsNotNull(prefab, "Boss phải có prefab vụ nổ");

        string cloneName = prefab.name + "(Clone)";
        Vector3 normalScale = prefab.transform.localScale;

        health.TakeDamage(9999);
        yield return null;

        Transform[] explosions = Object.FindObjectsByType<Transform>().Where(t => t.name == cloneName).ToArray();
        Assert.AreEqual(MeteorHealth.BossBurstCount, explosions.Length, "Boss chết: đúng 8 vụ nổ");

        foreach (Transform explosion in explosions)
            Assert.AreEqual(normalScale, explosion.localScale, "Vụ nổ cỡ thường (đúng ô pixel), không phóng to");

        float spreadX = explosions.Max(e => e.position.x) - explosions.Min(e => e.position.x);
        Assert.Greater(spreadX, 1f, "Các vụ nổ rải trên thân Boss");
    }
}
