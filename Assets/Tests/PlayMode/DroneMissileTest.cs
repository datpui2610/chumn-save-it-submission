using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class DroneMissileTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";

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

    private static IEnumerator LoadGame(bool stopWaves = true)
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        if (stopWaves)
            Object.FindFirstObjectByType<WaveManager>().StopWaves();
    }

    private static void Buy(ShopItemId id)
    {
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);
        CoinManager.Instance.AddCoins(1000);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(id), "Mua " + id + SetupHint);
    }

    private static MeteorSpawner Spawner => Object.FindFirstObjectByType<MeteorSpawner>();

    private static MeteorHealth SpawnMeteor(GameObject prefab, float x, float belowTop, int health = 1)
    {
        float y = Camera.main.transform.position.y + Camera.main.orthographicSize - belowTop;
        MeteorHealth meteor = Object.Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity).GetComponent<MeteorHealth>();
        meteor.maxHealth = health;
        meteor.SetupStats();
        Physics2D.SyncTransforms();
        return meteor;
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    [UnityTest]
    public IEnumerator Drone_HiddenUntilBought_ThenHoversNearChumn()
    {
        yield return LoadGame();

        DroneSkill drone = Object.FindFirstObjectByType<DroneSkill>();
        Assert.IsNotNull(drone, "Thiếu DroneSkill" + SetupHint);
        SpriteRenderer renderer = drone.GetComponent<SpriteRenderer>();

        yield return null;
        Assert.IsFalse(renderer.enabled, "Chưa mua thì chưa thấy Drone");

        Buy(ShopItemId.Drone);
        yield return null;

        Assert.IsTrue(renderer.enabled, "Mua xong phải thấy Drone");
        Assert.IsNotNull(renderer.sprite, "Drone chưa có hình" + SetupHint);
        Assert.Greater(renderer.sortingOrder, 5, "Drone phải vẽ trên máy bay");

        Transform player = Object.FindFirstObjectByType<PlayerMovement>().transform;
        Assert.Less(Vector2.Distance(drone.transform.position, player.position), 6f, "Drone phải ở cạnh Chumn ngay khi mua");
        Assert.Less(renderer.bounds.size.x, 4f, "Drone không được to hơn nhân vật quá nhiều");

        player.position += new Vector3(10f, 0f, 0f);
        Vector3 before = drone.transform.position;
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(drone.transform.position.x, before.x + 3f, "Drone phải bay theo Chumn");
    }

    [UnityTest]
    public IEnumerator Drone_ShootsLowestMeteor_WhichGivesCoin()
    {
        yield return LoadGame();

        MeteorHealth high = SpawnMeteor(Spawner.smallMeteorPrefab, -8f, 1f);
        MeteorHealth low = SpawnMeteor(Spawner.smallMeteorPrefab, -4f, 6f);

        Buy(ShopItemId.Drone);
        int coins = CoinManager.Instance.CurrentCoins;

        yield return WaitUntilOr(() => low == null, 3f);

        Assert.IsTrue(low == null, "Drone phải bắn nổ con thấp nhất");
        Assert.IsTrue(high != null, "Con cao hơn chưa tới lượt");
        Assert.AreEqual(coins + MeteorHealth.GetCoinReward(MeteorType.Type.Small), CoinManager.Instance.CurrentCoins, "Có coin như chém");

        Object.Destroy(high.gameObject);
    }

    [UnityTest]
    public IEnumerator Drone_DealsOneDamage_OnEachHit()
    {
        yield return LoadGame();

        MeteorHealth meteor = SpawnMeteor(Spawner.bigMeteorPrefab, -4f, 3f, 50);
        Buy(ShopItemId.Drone);

        yield return WaitUntilOr(() => meteor.CurrentHealth < 50, 3f);

        Assert.AreEqual(49, meteor.CurrentHealth, "Drone gây 1 sát thương mỗi viên");
        Object.Destroy(meteor.gameObject);
    }

    [UnityTest]
    public IEnumerator Drone_HoldsFire_WhenNotOwned_OrGamePaused()
    {
        yield return LoadGame();

        MeteorHealth meteor = SpawnMeteor(Spawner.smallMeteorPrefab, -4f, 3f);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsNull(Object.FindFirstObjectByType<Bullet>(), "Chưa mua thì không bắn");

        Time.timeScale = 0f;
        Buy(ShopItemId.Drone);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsNull(Object.FindFirstObjectByType<Bullet>(), "Shop / Pause thì không bắn");

        Time.timeScale = 1f;
        yield return WaitUntilOr(() => meteor == null, 3f);
        Assert.IsTrue(meteor == null, "Chơi tiếp thì bắn lại");
    }

    [UnityTest]
    public IEnumerator Missile_LaunchesFromPlane_Homes_DealsThree()
    {
        yield return LoadGame();

        MissileSkill skill = Object.FindFirstObjectByType<MissileSkill>();
        Assert.IsNotNull(skill, "Thiếu MissileSkill" + SetupHint);

        MeteorHealth meteor = SpawnMeteor(Spawner.bigMeteorPrefab, -20f, 3f, 50);
        Buy(ShopItemId.Missile);

        HomingMissile missile = null;
        yield return WaitUntilOr(() => (missile = Object.FindFirstObjectByType<HomingMissile>()) != null, 1f);
        Assert.IsTrue(missile != null, "Có meteor trên màn hình thì phải phóng tên lửa");

        Bounds plane = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>().bounds;
        Assert.IsTrue(plane.Contains(new Vector3(missile.transform.position.x, missile.transform.position.y, plane.center.z)), "Phóng từ máy bay");
        Assert.IsNotNull(missile.GetComponent<SpriteRenderer>().sprite, "Tên lửa chưa có hình" + SetupHint);

        yield return WaitUntilOr(() => meteor.CurrentHealth < 50, 4f);

        Assert.AreEqual(47, meteor.CurrentHealth, "Tên lửa gây 3 sát thương");

        yield return null;
        Assert.IsTrue(missile == null, "Trúng xong tên lửa biến mất");

        Object.Destroy(meteor.gameObject);
    }

    [UnityTest]
    public IEnumerator Missile_TargetDies_SwitchesToAnother()
    {
        yield return LoadGame();

        MeteorHealth low = SpawnMeteor(Spawner.smallMeteorPrefab, -6f, 8f);
        MeteorHealth high = SpawnMeteor(Spawner.bigMeteorPrefab, 10f, 2f, 50);
        Buy(ShopItemId.Missile);

        yield return WaitUntilOr(() => Object.FindFirstObjectByType<HomingMissile>() != null, 1f);
        Assert.IsNotNull(Object.FindFirstObjectByType<HomingMissile>());

        low.TakeDamage(low.CurrentHealth);

        yield return WaitUntilOr(() => high.CurrentHealth < 50, 4f);
        Assert.AreEqual(47, high.CurrentHealth, "Con đang đuổi đã nổ → đổi sang con còn lại");

        Object.Destroy(high.gameObject);
    }

    [UnityTest]
    public IEnumerator Missile_NoTargetsLeft_ExplodesOnItsOwn()
    {
        yield return LoadGame();

        MeteorHealth meteor = SpawnMeteor(Spawner.smallMeteorPrefab, -6f, 2f);
        Buy(ShopItemId.Missile);

        HomingMissile missile = null;
        yield return WaitUntilOr(() => (missile = Object.FindFirstObjectByType<HomingMissile>()) != null, 1f);
        Assert.IsTrue(missile != null);

        meteor.TakeDamage(meteor.CurrentHealth);

        yield return WaitUntilOr(() => missile == null, HomingMissile.LifeTime + 1f);
        Assert.IsTrue(missile == null, "Hết mục tiêu thì tên lửa tự nổ, không bay mãi");
    }

    [UnityTest]
    public IEnumerator Missile_OneAtATime_FollowsInterval()
    {
        yield return LoadGame();

        MeteorHealth meteor = SpawnMeteor(Spawner.bigMeteorPrefab, -6f, 2f, 500);
        Buy(ShopItemId.Missile);

        yield return WaitUntilOr(() => meteor.CurrentHealth < 500, 3f);
        Assert.AreEqual(497, meteor.CurrentHealth);

        yield return new WaitForSeconds(1f);
        Assert.AreEqual(497, meteor.CurrentHealth, "Chưa tới lượt phóng");
        Assert.IsNull(Object.FindFirstObjectByType<HomingMissile>(), "Chưa tới lượt phóng");

        Object.Destroy(meteor.gameObject);
    }

    [UnityTest]
    public IEnumerator BothWeapons_InRealWave_WaveStillFinishes()
    {
        yield return LoadGame(false);

        Buy(ShopItemId.Drone);
        Buy(ShopItemId.Missile);

        yield return WaitUntilOr(() => Time.timeScale == 0f, 25f);

        Assert.AreEqual(0f, Time.timeScale, "Hết Wave 1 phải mở Shop");
        Assert.AreEqual(0, Spawner.CurrentMeteorCount, "Bộ đếm phải về 0");
    }

    [UnityTest]
    public IEnumerator AutoWeapons_UsePixelCopies()
    {
        yield return LoadGame();

        DroneSkill drone = Object.FindAnyObjectByType<DroneSkill>();
        Assert.IsNotNull(drone, "Thiếu DroneSkill" + SetupHint);
        Sprite droneSprite = drone.GetComponent<SpriteRenderer>().sprite;
        Assert.AreEqual("drone_world", droneSprite.texture.name, "Drone trong màn chơi dùng bản sao pixel — chạy Tools > Chumn Shop > Setup Shop Tabs");
        Assert.AreEqual(FilterMode.Point, droneSprite.texture.filterMode);

        MissileSkill missile = Object.FindAnyObjectByType<MissileSkill>();
        Assert.IsNotNull(missile, "Thiếu MissileSkill" + SetupHint);
        var field = typeof(MissileSkill).GetField("missileSprite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var missileSprite = (Sprite)field.GetValue(missile);
        Assert.AreEqual("missile_world", missileSprite.texture.name, "Tên lửa trong màn chơi dùng bản sao pixel — chạy Tools > Chumn Shop > Setup Shop Tabs");
        Assert.AreEqual(FilterMode.Point, missileSprite.texture.filterMode);
    }
}
