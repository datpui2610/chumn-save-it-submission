using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ComboTest
{
    private const int NormalCoins = 10;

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
        MeteorMovement.SpeedFactor = 1f;
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();

        if (ComboTracker.Instance == null) new GameObject("ComboTest_Tracker").AddComponent<ComboTracker>();
        if (CoinDoubler.Instance == null) new GameObject("ComboTest_Doubler").AddComponent<CoinDoubler>();
        yield return null;
    }

    private static void BuyCombo(int levels)
    {
        CoinManager.Instance.AddCoins(1000);
        for (int i = 0; i < levels; i++)
            Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Combo), "Mua COMBO cấp " + (i + 1));
    }

    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();

    private static List<MeteorHealth> SpawnNormals(int count)
    {
        var result = new List<MeteorHealth>();
        for (int i = 0; i < count; i++)
        {
            GameObject go = Object.Instantiate(Spawner.normalMeteorPrefab, new Vector3(-12f + (i % 25), 12f, 0f), Quaternion.identity);
            result.Add(go.GetComponent<MeteorHealth>());
        }

        return result;
    }

    private static int KillAndMeasure(MeteorHealth meteor)
    {
        int before = CoinManager.Instance.CurrentCoins;
        meteor.TakeDamage(999);
        return CoinManager.Instance.CurrentCoins - before;
    }

    [UnityTest]
    public IEnumerator FifthKill_GetsOneAndHalf()
    {
        yield return LoadGame();
        BuyCombo(1);
        List<MeteorHealth> meteors = SpawnNormals(5);
        yield return null;

        for (int i = 0; i < 4; i++)
            Assert.AreEqual(NormalCoins, KillAndMeasure(meteors[i]), "Combo 1–4: x1");

        Assert.AreEqual(Mathf.RoundToInt(NormalCoins * 1.5f), KillAndMeasure(meteors[4]), "Con thứ 5 đã được x1.5");
        Assert.AreEqual(5, ComboTracker.Instance.Count);
    }

    [UnityTest]
    public IEnumerator NoComboBought_CoinsUnchanged()
    {
        yield return LoadGame();
        List<MeteorHealth> meteors = SpawnNormals(6);
        yield return null;

        foreach (MeteorHealth meteor in meteors)
            Assert.AreEqual(NormalCoins, KillAndMeasure(meteor), "Chưa mua COMBO → coin như cũ");

        Assert.AreEqual(0, ComboTracker.Instance.Count);
    }

    [UnityTest]
    public IEnumerator MeteorHitsShip_ResetsCombo()
    {
        yield return LoadGame();
        BuyCombo(1);
        List<MeteorHealth> first = SpawnNormals(3);
        yield return null;
        foreach (MeteorHealth meteor in first) meteor.TakeDamage(999);
        Assert.AreEqual(3, ComboTracker.Instance.Count);

        MeteorSpawner spawner = Spawner;
        spawner.SetMeteorCount(1);
        spawner.SpawnExtra(spawner.smallMeteorPrefab, 1, 10f, 1.3f, 0.01f, 1f, Color.red);

        float timeout = Time.realtimeSinceStartup + 20f;
        while (spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(0, spawner.CurrentMeteorCount, "Thiên thạch phải chạm tàu");
        Assert.AreEqual(0, ComboTracker.Instance.Count, "Thiên thạch đâm tàu → mất combo");
        Assert.AreEqual(1f, ComboTracker.Instance.Multiplier);
    }

    [UnityTest]
    public IEnumerator ShieldBlock_KeepsCombo()
    {
        yield return LoadGame();
        BuyCombo(1);
        List<MeteorHealth> meteors = SpawnNormals(4);
        yield return null;
        for (int i = 0; i < 3; i++) meteors[i].TakeDamage(999);

        meteors[3].BlockedByShield();
        yield return null;

        Assert.AreEqual(3, ComboTracker.Instance.Count, "Bị Khiên chặn không mất combo, cũng không cộng");
    }

    [UnityTest]
    public IEnumerator NoKillForThreeSeconds_Resets()
    {
        yield return LoadGame();
        BuyCombo(1);
        List<MeteorHealth> two = SpawnNormals(2);
        yield return null;
        foreach (MeteorHealth meteor in two) meteor.TakeDamage(999);
        Assert.AreEqual(2, ComboTracker.Instance.Count);

        yield return new WaitForSeconds(2.5f);
        Assert.AreEqual(2, ComboTracker.Instance.Count, "Chưa tới 3 giây vẫn giữ");

        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(0, ComboTracker.Instance.Count, "3 giây không phá con nào → mất combo");
    }

    [UnityTest]
    public IEnumerator BombManyKills_CappedAtLevel()
    {
        yield return LoadGame();
        BuyCombo(3);
        List<MeteorHealth> meteors = SpawnNormals(25);
        yield return null;

        int total = 0;
        foreach (MeteorHealth meteor in meteors)
            total += KillAndMeasure(meteor);

        Assert.AreEqual(25, ComboTracker.Instance.Count);
        Assert.AreEqual(3f, ComboTracker.Instance.Multiplier, 0.0001f);

        Assert.AreEqual(4 * 10 + 5 * 15 + 10 * 20 + 6 * 30, total, "Mỗi con nhân đúng bậc lúc nó bị phá");
    }

    [UnityTest]
    public IEnumerator Doubler_DoublesCoins_ThenExpires()
    {
        yield return LoadGame();
        List<MeteorHealth> first = SpawnNormals(1);
        yield return null;

        CoinDoubler.Instance.Activate();
        Assert.AreEqual(NormalCoins * 2, KillAndMeasure(first[0]), "Đang x2 Coin");

        yield return new WaitForSeconds(CoinDoubler.Duration + 0.1f);
        Assert.IsFalse(CoinDoubler.Instance.IsActive);

        List<MeteorHealth> second = SpawnNormals(1);
        yield return null;
        Assert.AreEqual(NormalCoins, KillAndMeasure(second[0]), "Hết 10 giây → x1");
    }

    [UnityTest]
    public IEnumerator SceneReload_NoStaleListeners()
    {
        yield return LoadGame();
        BuyCombo(1);
        yield return LoadGame();
        yield return LoadGame();
        BuyCombo(1);

        List<MeteorHealth> meteors = SpawnNormals(2);
        yield return null;

        Assert.AreEqual(NormalCoins, KillAndMeasure(meteors[0]));
        Assert.AreEqual(NormalCoins, KillAndMeasure(meteors[1]));
        Assert.AreEqual(2, ComboTracker.Instance.Count, "Chỉ ComboTracker của scene mới đếm (1 lần mỗi con)");
    }
}
