using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ChapterCarryOverTest
{
    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
        RunCarryOver.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
        RunCarryOver.Clear();
        Time.timeScale = 1f;
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator NextChapter_KeepsLevelsAndCoins_RestartReturnsToEntry()
    {
        ChapterRun.Select(0);
        yield return LoadGame();
        Object.FindAnyObjectByType<WaveManager>().StopWaves();

        UpgradeManager.Instance.TryGrantFreeLevel(ShopUpgradeUI.UpgradeType.Gun);
        UpgradeManager.Instance.TryGrantFreeLevel(ShopUpgradeUI.UpgradeType.AttackDamage);
        ShopCatalog.Instance.TryGrantFreeLevel(ShopItemId.Shield);
        CoinManager.Instance.AddCoins(130);
        int damage = UpgradeManager.Instance.GetAttackDamage();

        RunCarryOver.SaveCurrent(1);
        ChapterRun.Select(1);
        yield return LoadGame();

        Assert.AreEqual(1, UpgradeManager.Instance.GunLevel, "Súng mang sang");
        Assert.AreEqual(2, UpgradeManager.Instance.AttackDamageLevel);
        Assert.AreEqual(damage, UpgradeManager.Instance.GetAttackDamage(), "Sát thương mang sang");
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Shield), "Khiên mang sang");
        Assert.AreEqual(130, CoinManager.Instance.CurrentCoins, "Coin mang sang, không cộng coin khởi đầu");
        ShopManager shop = Object.FindAnyObjectByType<ShopManager>();
        float timeout = Time.realtimeSinceStartup + 6f;
        while (!shop.IsShopOpen && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.IsTrue(shop.IsShopOpen, "Có coin mang sang → mở Shop trước đợt đầu");

        ShopCatalog.Instance.TryGrantFreeLevel(ShopItemId.Bomb);
        CoinManager.Instance.AddCoins(500);
        yield return LoadGame();
        Assert.AreEqual(0, ShopCatalog.Instance.GetLevel(ShopItemId.Bomb), "Không giữ đồ mua trong lần thua");
        Assert.AreEqual(130, CoinManager.Instance.CurrentCoins);
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Shield));
    }

    [UnityTest]
    public IEnumerator ChapterComplete_SavesGear_MenuKeepsIt()
    {
        ChapterRun.Select(1);
        yield return LoadGame();
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
        UpgradeManager.Instance.TryGrantFreeLevel(ShopUpgradeUI.UpgradeType.Gun);
        ShopCatalog.Instance.TryGrantFreeLevel(ShopItemId.Shield);
        CoinManager.Instance.AddCoins(640);

        ChapterCompleteScreen complete = Object.FindAnyObjectByType<ChapterCompleteScreen>();
        complete.Show("", "", 1);
        complete.Hide();

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;

        ChapterRun.Select(2);
        yield return LoadGame();
        Assert.AreEqual(640, CoinManager.Instance.CurrentCoins, "Thoát ra menu rồi vào chương 3: coin còn");
        Assert.AreEqual(1, UpgradeManager.Instance.GunLevel, "Súng còn");
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Shield), "Khiên còn");

        ChapterRun.Select(0);
        yield return LoadGame();
        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins, "Chương 1 luôn bắt đầu từ đầu");
        Assert.AreEqual(0, UpgradeManager.Instance.GunLevel);
    }

    [UnityTest]
    public IEnumerator NoSave_StartsEmpty_NoStartCoins()
    {
        RunCarryOver.Clear();
        ChapterRun.Select(2);
        yield return LoadGame();

        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins, "Bỏ coin khởi đầu (2026-11-28)");
        Assert.AreEqual(0, UpgradeManager.Instance.GunLevel);
        Assert.IsFalse(Object.FindAnyObjectByType<ShopManager>().IsShopOpen, "0 coin → không mở Shop trước đợt đầu");
    }
}
