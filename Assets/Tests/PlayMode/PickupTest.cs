using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PickupTest
{
    private const float DeckTolerance = 0.05f;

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

    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();
    private static PickupItem[] Items => Object.FindObjectsByType<PickupItem>();

    private static IEnumerator LoadGame(float chance = 1f)
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();

        if (ItemDropper.Instance == null) new GameObject("PickupTest_Dropper").AddComponent<ItemDropper>();
        if (CoinDoubler.Instance == null) new GameObject("PickupTest_Doubler").AddComponent<CoinDoubler>();
        yield return null;

        CoinManager.Instance.AddCoins(1000);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Lucky), "Mua LUCKY");
        ItemDropper.Instance.ChanceOverride = chance;

        Transform player = Object.FindAnyObjectByType<PlayerMovement>().transform;
        player.position = new Vector3(0f, player.position.y, player.position.z);
        yield return new WaitForFixedUpdate();
    }

    private static void KillAt(GameObject prefab, Vector2 position)
    {
        GameObject go = Object.Instantiate(prefab, position, Quaternion.identity);
        go.GetComponent<MeteorHealth>().TakeDamage(9999);
    }

    private static float Bottom(PickupItem item) => item.GetComponent<SpriteRenderer>().bounds.min.y;

    private static IEnumerator WaitLanded(PickupItem item, float timeout = 5f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (item != null && !item.Landed && Time.realtimeSinceStartup < end)
            yield return null;
    }

    [UnityTest]
    public IEnumerator KilledMeteor_DropsItem_LandsOnDeck()
    {
        yield return LoadGame();
        KillAt(Spawner.normalMeteorPrefab, new Vector2(5f, 10f));
        yield return null;

        Assert.AreEqual(1, Items.Length, "LUCKY + tỉ lệ 100% → rơi 1 vật phẩm");
        PickupItem item = Items[0];
        yield return WaitLanded(item);

        Assert.IsTrue(item.Landed, "Vật phẩm phải chạm mặt tàu");
        Assert.AreEqual(Spawner.ImpactY, Bottom(item), DeckTolerance, "Nằm đúng mặt trên thân tàu");
        Assert.AreEqual(5f, item.transform.position.x, 0.01f, "Rơi thẳng đứng (không bị gió)");
    }

    [UnityTest]
    public IEnumerator Boss_AlwaysDrops()
    {
        yield return LoadGame(0f);
        KillAt(Spawner.normalMeteorPrefab, new Vector2(-5f, 10f));
        yield return null;
        Assert.AreEqual(0, Items.Length, "Tỉ lệ 0 → thiên thạch thường không rơi");

        KillAt(Spawner.BossMeteorPrefab, new Vector2(0f, 10f));
        yield return null;
        Assert.AreEqual(1, Items.Length, "Boss luôn rơi 1 vật phẩm");
    }

    [UnityTest]
    public IEnumerator BelowDeck_SnapsToDeck()
    {
        yield return LoadGame();
        KillAt(Spawner.normalMeteorPrefab, new Vector2(3f, Spawner.ImpactY - 2f));
        yield return null;
        yield return null;

        PickupItem item = Items.Single();
        Assert.IsTrue(item.Landed, "Sinh ra dưới mặt tàu → đặt ngay lên mặt tàu");
        Assert.AreEqual(Spawner.ImpactY, Bottom(item), DeckTolerance);
    }

    [UnityTest]
    public IEnumerator OutsideRange_Clamped()
    {
        yield return LoadGame();
        KillAt(Spawner.normalMeteorPrefab, new Vector2(25f, 10f));
        yield return null;

        Assert.AreEqual(ItemDropper.MaxX, Items.Single().transform.position.x, 0.01f, "Kẹp vào khoảng Chumn chạy tới được");
    }

    [UnityTest]
    public IEnumerator PlayerTouches_PicksUp()
    {
        yield return LoadGame();
        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        Assert.IsNotNull(player);

        float itemX = player.transform.position.x + 8f;
        KillAt(Spawner.normalMeteorPrefab, new Vector2(itemX, 10f));
        yield return null;
        PickupItem item = Items.Single();
        yield return WaitLanded(item);
        Assert.IsTrue(item.Landed);

        PickupType type = item.Type;
        int hpBefore = Object.FindAnyObjectByType<PlanetHealth>().CurrentHealth;
        player.transform.position = new Vector3(itemX, player.transform.position.y, player.transform.position.z);
        yield return new WaitForFixedUpdate();
        yield return null;
        yield return null;

        Assert.IsTrue(item == null, "Chumn chạm vào → nhặt (vật phẩm mất)");
        if (type == PickupType.DoubleCoin)
            Assert.IsTrue(CoinDoubler.Instance.IsActive, "Nhặt x2 Coin");
        else
            Assert.GreaterOrEqual(Object.FindAnyObjectByType<PlanetHealth>().CurrentHealth, hpBefore, "Nhặt Hộp sửa tàu");
    }

    [UnityTest]
    public IEnumerator Repair_HealsTen_NotOverMax()
    {
        yield return LoadGame();
        PlanetHealth planet = Object.FindAnyObjectByType<PlanetHealth>();

        planet.TakeDamage(50);
        ItemDropper.Instance.Apply(PickupType.Repair, Vector3.zero);
        Assert.AreEqual(60, planet.CurrentHealth);

        planet.Heal(planet.MaxHealth);
        planet.TakeDamage(5);
        ItemDropper.Instance.Apply(PickupType.Repair, Vector3.zero);
        Assert.AreEqual(planet.MaxHealth, planet.CurrentHealth, "Không vượt máu tối đa");
        yield return null;
    }

    [UnityTest]
    public IEnumerator Expires_AfterSixSeconds()
    {
        yield return LoadGame();
        KillAt(Spawner.normalMeteorPrefab, new Vector2(-10f, 10f));
        yield return null;
        PickupItem item = Items.Single();
        yield return WaitLanded(item);

        yield return new WaitForSeconds(PickupItem.LifeTime - 0.5f);
        Assert.IsTrue(item != null, "Chưa hết 6 giây");

        yield return new WaitForSeconds(0.7f);
        Assert.IsTrue(item == null, "Hết 6 giây → mất");
        Assert.AreEqual(0, ItemDropper.Instance.AliveCount);
    }

    [UnityTest]
    public IEnumerator MaxThreeItems()
    {
        yield return LoadGame();
        for (int i = 0; i < 10; i++)
            KillAt(Spawner.normalMeteorPrefab, new Vector2(-12f + i * 2.5f, 10f));
        yield return null;

        Assert.AreEqual(3, ItemDropper.Instance.AliveCount);
        Assert.AreEqual(3, Items.Length);
    }

    [UnityTest]
    public IEnumerator WaveStillEnds_WithItems()
    {
        yield return LoadGame();
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        MeteorSpawner spawner = Spawner;
        waves.StartWaves(1);

        bool sawItem = false;
        bool doublerOn = false;
        float end = Time.realtimeSinceStartup + 60f;
        while (Time.timeScale > 0f && Time.realtimeSinceStartup < end)
        {
            foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
                if (meteor.transform.position.y < 14f) meteor.TakeDamage(9999);

            sawItem |= Items.Length > 0;
            if (!doublerOn && spawner.CurrentMeteorCount == 0 && sawItem)
            {
                CoinDoubler.Instance.Activate();
                doublerOn = true;
            }

            yield return null;
        }

        Assert.AreEqual(0f, Time.timeScale, "Wave 1 phải hết và mở Shop (không treo vì vật phẩm)");
        Assert.IsTrue(sawItem, "Trong Wave có vật phẩm rơi");
        Assert.AreEqual(0, ItemDropper.Instance.AliveCount, "Mở Shop → vật phẩm bị xóa");
        Assert.IsTrue(CoinDoubler.Instance.IsActive, "x2 Coin giữ số giây còn dư cho Wave sau");
    }

    [UnityTest]
    public IEnumerator TimeScaleZero_FreezesItemAndDoubler()
    {
        yield return LoadGame();
        KillAt(Spawner.normalMeteorPrefab, new Vector2(8f, 10f));
        yield return null;
        PickupItem item = Items.Single();
        yield return WaitLanded(item);
        CoinDoubler.Instance.Activate();
        yield return null;

        float remaining = CoinDoubler.Instance.Remaining;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(PickupItem.LifeTime + 1f);

        Assert.IsTrue(item != null, "Game dừng → vật phẩm không hết giờ");
        Assert.AreEqual(remaining, CoinDoubler.Instance.Remaining, 0.0001f, "Game dừng → giờ x2 đứng yên");
    }

    [UnityTest]
    public IEnumerator StopWaves_ClearsItems()
    {
        yield return LoadGame();
        KillAt(Spawner.normalMeteorPrefab, new Vector2(-6f, 10f));
        KillAt(Spawner.normalMeteorPrefab, new Vector2(6f, 10f));
        yield return null;
        Assert.AreEqual(2, ItemDropper.Instance.AliveCount);

        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        waves.StartWaves(1);
        yield return null;
        waves.StopWaves();
        yield return null;

        Assert.AreEqual(0, ItemDropper.Instance.AliveCount);
        Assert.AreEqual(0, Items.Length);
    }
}
