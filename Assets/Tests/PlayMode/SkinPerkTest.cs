using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SkinPerkTest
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

    private static SkinSettings[] all;

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    private static SkinPerkRunner Wear(params string[] skinIds)
    {
        all = SkinSettings.CreateDefaults();
        SkinManager.UnlockAll(all);
        foreach (string id in skinIds)
            SkinManager.Equip(all.First(s => s.skinId == id));

        GameObject host = new GameObject("TestSkinApplier");
        SkinApplier applier = host.AddComponent<SkinApplier>();
        applier.Configure(all.Select(SkinData.Create).ToArray());
        applier.Apply();
        return host.GetComponent<SkinPerkRunner>();
    }

    private static int TotalLevels()
    {
        UpgradeManager up = UpgradeManager.Instance;
        int sum = up.AttackDamageLevel + up.AttackSpeedLevel + up.MoveSpeedLevel + up.GunLevel;
        foreach (ShopItemId id in System.Enum.GetValues(typeof(ShopItemId)))
            sum += ShopCatalog.Instance.GetLevel(id);
        return sum;
    }

    [UnityTest]
    public IEnumerator Military_ShipMaxHealth110_StartsFull()
    {
        yield return LoadGame();
        PlanetHealth planet = Object.FindAnyObjectByType<PlanetHealth>();
        int baseMax = planet.MaxHealth;

        Wear("ship_ember");

        Assert.AreEqual(baseMax + 10, planet.MaxHealth);
        Assert.AreEqual(baseMax + 10, planet.CurrentHealth, "Vào trận đầy máu");
        planet.TakeDamage(20);
        planet.Heal(50);
        Assert.AreEqual(baseMax + 10, planet.CurrentHealth, "Hồi máu không vượt máu tối đa mới");
    }

    [UnityTest]
    public IEnumerator Ninja_Knight_Robot_ChangePlayerStats()
    {
        yield return LoadGame();
        UpgradeManager up = UpgradeManager.Instance;
        float speed = up.GetMoveSpeed();
        int damage = up.GetAttackDamage();
        Assert.IsFalse(up.HasGun);

        Wear("chumn_ember");
        Assert.AreEqual(speed * 1.1f, up.GetMoveSpeed(), 0.001f, "NINJA chạy nhanh hơn 10%");
        Assert.AreEqual(damage, up.GetAttackDamage());

        Wear("chumn_mint");
        Assert.AreEqual(damage + 1, up.GetAttackDamage(), "KNIGHT chém +1");
        Assert.AreEqual(speed, up.GetMoveSpeed(), 0.001f, "Đổi skin thì thôi tác dụng skin cũ");

        Wear("chumn_violet");
        Assert.IsTrue(up.HasGun, "ROBOT có súng cấp 1");
        Assert.AreEqual(1, up.GunLevel);
    }

    [UnityTest]
    public IEnumerator Royal_Adds20CoinsPerClearedWave_NotOnStop()
    {
        yield return LoadGame();
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        Wear("ship_gold");
        int coins = CoinManager.Instance.CurrentCoins;

        waves.OnWaveCleared?.Invoke(3);
        Assert.AreEqual(coins + 20, CoinManager.Instance.CurrentCoins);

        waves.StopWaves();
        Assert.AreEqual(coins + 20, CoinManager.Instance.CurrentCoins, "Dừng đợt / Game Over không cộng");
    }

    [UnityTest]
    public IEnumerator Future_FreeLevelOnlyEveryFifthWave()
    {
        yield return LoadGame();
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        Wear("ship_ocean");
        int before = TotalLevels();

        waves.OnWaveCleared?.Invoke(4);
        Assert.AreEqual(before, TotalLevels(), "Đợt 4 không có quà");

        waves.OnWaveCleared?.Invoke(5);
        Assert.AreEqual(before + 1, TotalLevels(), "Đợt 5: đúng +1 cấp một món");
        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins, "Quà miễn phí, không trừ / cộng coin");
    }

    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();

    private static IEnumerator KillAllMeteors()
    {
        float timeout = Time.realtimeSinceStartup + 20f;
        while (Spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
        {
            foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
                meteor.TakeDamage(999);
            yield return null;
        }
        Assert.AreEqual(0, Spawner.CurrentMeteorCount, "Không giết hết được thiên thạch");
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    private static IEnumerator StartFastWave(int wave)
    {
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        waves.startingSpawnInterval = 0.05f;
        waves.minimumSpawnInterval = 0.05f;
        waves.StartWaves(wave);
        yield return KillAllMeteors();
    }

    [UnityTest]
    public IEnumerator Royal_RealWave_CoinsBeforeShop()
    {
        yield return LoadGame();
        Wear("ship_gold");
        ShopManager shop = Object.FindAnyObjectByType<ShopManager>();

        yield return StartFastWave(3);
        int coinsAfterKills = CoinManager.Instance.CurrentCoins;
        yield return WaitUntilOr(() => shop.IsShopOpen, 5f);

        Assert.IsTrue(shop.IsShopOpen);
        Assert.AreEqual(coinsAfterKills + 20, CoinManager.Instance.CurrentCoins, "+20 coin trước khi mở cửa hàng");
    }

    [UnityTest]
    public IEnumerator Royal_GameOverDuringBreak_NoCoins()
    {
        yield return LoadGame();
        Wear("ship_gold");

        yield return StartFastWave(3);
        int coins = CoinManager.Instance.CurrentCoins;
        PlanetHealth planet = Object.FindAnyObjectByType<PlanetHealth>();
        planet.TakeDamage(planet.CurrentHealth);
        yield return new WaitForSecondsRealtime(3f);

        Assert.AreEqual(coins, CoinManager.Instance.CurrentCoins, "Game Over không cộng coin");
    }

    [UnityTest]
    public IEnumerator Royal_ChapterEnd_RewardKeptForNextChapter()
    {
        yield return LoadGame();
        Wear("ship_gold");
        ChapterCompleteScreen complete = Object.FindAnyObjectByType<ChapterCompleteScreen>();
        Assert.IsNotNull(complete, "Scene Game phải có màn HOÀN THÀNH CHƯƠNG");

        yield return StartFastWave(10);
        int coins = CoinManager.Instance.CurrentCoins;
        yield return WaitUntilOr(() => complete.IsShowing, 5f);

        Assert.IsTrue(complete.IsShowing);
        Assert.AreEqual(coins + 20, CoinManager.Instance.CurrentCoins, "Đợt cuối chương vẫn có quà");
        Assert.AreEqual(coins + 20, RunCarryOver.RestoreFor(1), "Quà đi theo sang chương sau");
    }

    [UnityTest]
    public IEnumerator Future_ChapterEnd_SpinsBeforeCompleteScreen_LevelCarriesOver()
    {
        yield return LoadGame();
        Wear("ship_ocean");
        ChapterCompleteScreen complete = Object.FindAnyObjectByType<ChapterCompleteScreen>();
        FreeSpinScreen spin = Object.FindAnyObjectByType<FreeSpinScreen>();

        yield return StartFastWave(10);
        yield return WaitUntilOr(() => spin.IsShowing, 5f);
        Assert.IsTrue(spin.IsShowing, "Hết đợt 10 (cuối chương) vẫn quay thưởng");
        Assert.IsFalse(complete.IsShowing, "Quay xong mới hiện HOÀN THÀNH CHƯƠNG");

        ShopItemId won = spin.WinnerId;
        spin.Skip();
        spin.ContinueButton.onClick.Invoke();
        yield return WaitUntilOr(() => complete.IsShowing, 3f);
        Assert.IsTrue(complete.IsShowing);
        Assert.AreEqual(0f, Time.timeScale);

        complete.NextChapter();
        yield return WaitUntilOr(() => Object.FindAnyObjectByType<WaveManager>() != null && Object.FindAnyObjectByType<WaveManager>().CurrentWave == 11, 5f);
        yield return null;
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(won), "Món trúng còn ở chương sau");
    }

    [UnityTest]
    public IEnumerator Future_AllMaxed_GrantsCoins()
    {
        yield return LoadGame();
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        Wear("ship_ocean");

        UpgradeManager up = UpgradeManager.Instance;
        foreach (ShopUpgradeUI.UpgradeType type in new[] { ShopUpgradeUI.UpgradeType.AttackDamage, ShopUpgradeUI.UpgradeType.AttackSpeed, ShopUpgradeUI.UpgradeType.MoveSpeed, ShopUpgradeUI.UpgradeType.Gun })
            while (up.TryGrantFreeLevel(type)) { }
        foreach (ShopItemId id in System.Enum.GetValues(typeof(ShopItemId)))
            while (ShopCatalog.Instance.TryGrantFreeLevel(id)) { }

        int levels = TotalLevels();
        waves.OnWaveCleared?.Invoke(5);
        Assert.AreEqual(levels, TotalLevels(), "Mọi món đã tối đa → không nâng gì, không lỗi");
        Assert.AreEqual(FreeSpinMath.AllMaxedCoins, CoinManager.Instance.CurrentCoins, "Thay bằng xu, không im lặng");
    }

    [UnityTest]
    public IEnumerator DefaultSkins_ChangeNothing()
    {
        yield return LoadGame();
        UpgradeManager up = UpgradeManager.Instance;
        PlanetHealth planet = Object.FindAnyObjectByType<PlanetHealth>();
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        float speed = up.GetMoveSpeed();
        int damage = up.GetAttackDamage();
        int max = planet.MaxHealth;
        int levels = TotalLevels();

        Wear("chumn_default", "ship_default");
        waves.OnWaveCleared?.Invoke(5);

        Assert.AreEqual(speed, up.GetMoveSpeed(), 0.001f);
        Assert.AreEqual(damage, up.GetAttackDamage());
        Assert.AreEqual(max, planet.MaxHealth);
        Assert.AreEqual(levels, TotalLevels());
        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins);
        Assert.IsFalse(up.HasGun);
    }
}
