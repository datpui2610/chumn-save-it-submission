using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WaveDebugJumpTest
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
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator GoToWave28_RunsChapter3_AsTestRun()
    {
        ChapterRun.Select(0);
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        Assert.IsTrue(waves.CountsForRecord, "Chơi chương 1 từ menu → tính kỷ lục");

        Object.FindAnyObjectByType<ShopManager>().OpenShop();
        waves.DebugGoToWave(28);
        yield return null;

        Assert.AreEqual(28, waves.CurrentWave);
        Assert.IsTrue(waves.IsTestRun);
        Assert.IsFalse(waves.CountsForRecord, "Lượt thử không ghi BEST / STAR");

        waves.DebugGoToWave(99);
        yield return null;
        Assert.AreEqual(WaveManager.DebugMaxWave, waves.CurrentWave, "Kẹp tối đa đợt 30");
    }
}
