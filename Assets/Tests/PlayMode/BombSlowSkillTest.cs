using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BombSlowSkillTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";
    private const float SpeedTolerance = 0.01f;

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

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    private static BombSkill BuyBomb(int levels = 1)
    {
        BombSkill bomb = Object.FindFirstObjectByType<BombSkill>();
        Assert.IsNotNull(bomb, "Thiếu BombSkill" + SetupHint);

        CoinManager.Instance.AddCoins(1000);
        for (int i = 0; i < levels; i++)
            Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Bomb), "Mua Bom");

        return bomb;
    }

    private static SlowTimeSkill BuySlow()
    {
        SlowTimeSkill slow = Object.FindFirstObjectByType<SlowTimeSkill>();
        Assert.IsNotNull(slow, "Thiếu SlowTimeSkill" + SetupHint);

        CoinManager.Instance.AddCoins(1000);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.SlowTime), "Mua Làm chậm");
        return slow;
    }

    private static MeteorHealth SpawnOnScreen(GameObject prefab, float x = -10f)
    {
        float y = Camera.main.transform.position.y + Camera.main.orthographicSize - 2f;
        MeteorHealth meteor = Object.Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity).GetComponent<MeteorHealth>();
        Physics2D.SyncTransforms();
        return meteor;
    }

    private static float FallSpeed(MeteorHealth meteor)
    {
        return -meteor.GetComponent<Rigidbody2D>().linearVelocity.y;
    }

    private static MeteorSpawner Spawner => Object.FindFirstObjectByType<MeteorSpawner>();

    [UnityTest]
    public IEnumerator Bomb_DestroysOnScreenMeteors_GivesCoins_KeepsThoseAbove()
    {
        yield return LoadGame();
        BombSkill bomb = BuyBomb();

        MeteorHealth small = SpawnOnScreen(Spawner.smallMeteorPrefab, -10f);
        MeteorHealth normal = SpawnOnScreen(Spawner.normalMeteorPrefab, -4f);

        float aboveY = Camera.main.transform.position.y + Camera.main.orthographicSize + 8f;
        MeteorHealth above = Object.Instantiate(Spawner.smallMeteorPrefab, new Vector3(4f, aboveY, 0f), Quaternion.identity).GetComponent<MeteorHealth>();

        int destroyed = 0;
        int aboveDestroyed = 0;
        small.OnMeteorDestroyed += _ => destroyed++;
        normal.OnMeteorDestroyed += _ => destroyed++;
        above.OnMeteorDestroyed += _ => aboveDestroyed++;

        int coins = CoinManager.Instance.CurrentCoins;
        Assert.IsTrue(bomb.TryActivate(), "Bấm E");

        Assert.AreEqual(2, destroyed, "Meteor trên màn hình phải nổ, mỗi con 1 sự kiện");
        Assert.AreEqual(0, aboveDestroyed, "Meteor chưa vào màn hình không bị phá");
        Assert.AreEqual(
            coins + MeteorHealth.GetCoinReward(MeteorType.Type.Small) + MeteorHealth.GetCoinReward(MeteorType.Type.Normal),
            CoinManager.Instance.CurrentCoins,
            "Bom cho coin như chém");

        Object.Destroy(above.gameObject);
    }

    [UnityTest]
    public IEnumerator Bomb_BossOnlyLosesHp()
    {
        yield return LoadGame();
        BombSkill bomb = BuyBomb(3);

        MeteorHealth boss = SpawnOnScreen(Spawner.BossMeteorPrefab);
        boss.maxHealth = 15;
        boss.SetupStats();

        int destroyed = 0;
        boss.OnMeteorDestroyed += _ => destroyed++;

        Assert.IsTrue(bomb.TryActivate());
        Assert.AreEqual(3, boss.CurrentHealth, "Boss mất đúng 12 máu ở cấp 3");
        Assert.AreEqual(0, destroyed);

        yield return null;
        Assert.IsTrue(boss != null, "Boss còn sống");
        Object.Destroy(boss.gameObject);
    }

    [UnityTest]
    public IEnumerator Bomb_RespectsOwnershipCooldownAndPause()
    {
        yield return LoadGame();

        BombSkill bomb = Object.FindFirstObjectByType<BombSkill>();
        Assert.IsNotNull(bomb, "Thiếu BombSkill" + SetupHint);
        Assert.IsFalse(bomb.IsOwned, "Chưa mua");
        Assert.IsFalse(bomb.TryActivate(), "Chưa mua thì không dùng được");

        BuyBomb();

        Time.timeScale = 0f;
        Assert.IsFalse(bomb.TryActivate(), "Shop / Pause thì không dùng được");
        Time.timeScale = 1f;

        Assert.IsTrue(bomb.TryActivate());
        Assert.AreEqual(BombSkill.GetCooldown(1), bomb.CooldownRemaining, 0.1f, "Dùng xong bắt đầu hồi chiêu");
        Assert.IsFalse(bomb.IsActive, "Bom nổ ngay, không có thời gian giữ");
        Assert.Less(bomb.CooldownProgress, 0.01f);
        Assert.IsFalse(bomb.TryActivate(), "Đang hồi chiêu");
    }

    [UnityTest]
    public IEnumerator Bomb_InRealWave_CounterDropsByKilledCount()
    {
        yield return LoadGame();
        BombSkill bomb = BuyBomb();

        MeteorHealth[] meteors = new MeteorHealth[0];
        float timeout = Time.realtimeSinceStartup + 6f;
        while (meteors.Length == 0 && Time.realtimeSinceStartup < timeout)
        {
            yield return null;
            meteors = Object.FindObjectsByType<MeteorHealth>(FindObjectsSortMode.None);
        }

        Assert.Greater(meteors.Length, 0, "Wave 1 phải sinh meteor");

        int before = Spawner.CurrentMeteorCount;
        Assert.IsTrue(bomb.TryActivate());
        Assert.AreEqual(before - meteors.Length, Spawner.CurrentMeteorCount, "Bộ đếm phải giảm đúng số đã phá");
    }

    [UnityTest]
    public IEnumerator Bomb_Flash_CoversScreen_ThenDisappears()
    {
        yield return LoadGame();
        BombSkill bomb = BuyBomb();
        Assert.IsTrue(bomb.TryActivate());

        GameObject flash = GameObject.Find(BombSkill.FlashName);
        Assert.IsNotNull(flash, "Bom phải chớp màn hình");
        AssertCoversCamera(flash.GetComponent<SpriteRenderer>());

        yield return new WaitForSecondsRealtime(1f);
        Assert.IsTrue(flash == null, "Chớp xong phải tự xóa");
    }

    [UnityTest]
    public IEnumerator Slow_HalvesAllMeteors_KeepsTimeScale_ThenRestores()
    {
        yield return LoadGame();
        SlowTimeSkill slow = BuySlow();

        MeteorHealth meteor = SpawnOnScreen(Spawner.smallMeteorPrefab, -10f);
        MeteorHealth boss = SpawnOnScreen(Spawner.BossMeteorPrefab, 10f);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        float meteorSpeed = FallSpeed(meteor);
        float bossSpeed = FallSpeed(boss);
        Assert.Greater(meteorSpeed, 0f);
        Assert.Greater(bossSpeed, 0f);

        Assert.IsTrue(slow.TryActivate(), "Bấm R");
        Assert.IsTrue(slow.IsActive);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Assert.AreEqual(1f, Time.timeScale, "Chỉ meteor chậm, không đụng timeScale (Chumn vẫn nhanh như cũ)");
        Assert.AreEqual(meteorSpeed * SlowTimeSkill.SlowFactor, FallSpeed(meteor), SpeedTolerance, "Meteor thường");
        Assert.AreEqual(bossSpeed * SlowTimeSkill.SlowFactor, FallSpeed(boss), SpeedTolerance, "Boss cũng chậm");

        MeteorHealth late = SpawnOnScreen(Spawner.smallMeteorPrefab, -16f);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(meteorSpeed * SlowTimeSkill.SlowFactor, FallSpeed(late), SpeedTolerance, "Meteor mới sinh");

        float timeout = Time.realtimeSinceStartup + SlowTimeSkill.GetDuration(1) + 1f;
        while (slow.IsActive && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.IsFalse(slow.IsActive, "Hết giờ");
        Assert.AreEqual(SlowTimeSkill.GetCooldown(1), slow.CooldownRemaining, 0.5f, "Hết giờ mới bắt đầu hồi chiêu");
        Assert.IsFalse(slow.TryActivate(), "Đang hồi chiêu");

        MeteorHealth after = SpawnOnScreen(Spawner.smallMeteorPrefab, -20f);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(meteorSpeed, FallSpeed(after), SpeedTolerance, "Hết giờ phải trả tốc độ về như cũ");

        foreach (MeteorHealth m in new[] { meteor, boss, late, after })
            if (m != null) Object.Destroy(m.gameObject);
    }

    [UnityTest]
    public IEnumerator Slow_SceneReload_ResetsSpeed()
    {
        yield return LoadGame();
        SlowTimeSkill slow = BuySlow();
        Assert.IsTrue(slow.TryActivate());
        Assert.AreEqual(SlowTimeSkill.SlowFactor, MeteorMovement.SpeedFactor, 0.0001f);

        yield return LoadGame();
        Assert.AreEqual(1f, MeteorMovement.SpeedFactor, 0.0001f);
    }

    [UnityTest]
    public IEnumerator Slow_Tint_ShowsWhileActive_ThenClears()
    {
        yield return LoadGame();
        SlowTimeSkill slow = BuySlow();
        Assert.IsTrue(slow.TryActivate());

        yield return new WaitForSecondsRealtime(0.4f);

        GameObject tint = GameObject.Find(SlowTimeSkill.TintName);
        Assert.IsNotNull(tint, "Làm chậm phải ám màu màn hình");
        SpriteRenderer renderer = tint.GetComponent<SpriteRenderer>();
        Assert.Greater(renderer.color.a, 0.05f, "Đang chậm thì thấy lớp màu");
        Assert.Less(renderer.color.a, 0.5f, "Không được che mất meteor");
        Assert.Greater(renderer.color.b, renderer.color.r, "Lớp màu xanh");
        AssertCoversCamera(renderer);

        float timeout = Time.realtimeSinceStartup + SlowTimeSkill.GetDuration(1) + 1f;
        while (slow.IsActive && Time.realtimeSinceStartup < timeout)
            yield return null;

        yield return new WaitForSecondsRealtime(0.6f);
        Assert.AreEqual(0f, renderer.color.a, 0.001f, "Hết giờ lớp màu phải tắt hẳn");
    }

    private static void AssertCoversCamera(SpriteRenderer renderer)
    {
        Assert.Less(renderer.sortingOrder, 10, "Lớp phủ phải nằm dưới nhân vật");

        Camera camera = Camera.main;
        Bounds bounds = renderer.bounds;
        float halfHeight = camera.orthographicSize;
        float halfWidth = halfHeight * camera.aspect;
        Vector3 center = camera.transform.position;

        Assert.LessOrEqual(bounds.min.x, center.x - halfWidth, "Hở bên trái");
        Assert.GreaterOrEqual(bounds.max.x, center.x + halfWidth, "Hở bên phải");
        Assert.LessOrEqual(bounds.min.y, center.y - halfHeight, "Hở bên dưới");
        Assert.GreaterOrEqual(bounds.max.y, center.y + halfHeight, "Hở bên trên");
    }
}
