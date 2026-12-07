using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WindFallTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const int ChapterTwoWave = 11;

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
        MeteorMovement.SpeedFactor = 1f;
    }

    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    private static IEnumerator SpawnOne(float windRatio, System.Action<MeteorMovement> found)
    {
        MeteorSpawner spawner = Spawner;
        spawner.WindRatio = windRatio;
        spawner.SetMeteorCount(1);
        spawner.StartCoroutine(spawner.SpawnWave(1, 0.1f, ChapterTwoWave));

        MeteorMovement meteor = null;
        yield return WaitUntilOr(() => (meteor = Object.FindAnyObjectByType<MeteorMovement>()) != null, 3f);
        Assert.IsNotNull(meteor, "Không thấy thiên thạch sinh ra");
        found(meteor);
    }

    private static IEnumerator FixedSteps(int count)
    {
        for (int i = 0; i < count; i++)
            yield return new WaitForFixedUpdate();
    }

    [UnityTest]
    public IEnumerator Meteor_FallsDiagonallyWithWind()
    {
        yield return LoadGame();

        float ratio = ChapterManager.GetWindRatio(25f, 1);
        MeteorMovement meteor = null;
        yield return SpawnOne(ratio, m => meteor = m);
        yield return FixedSteps(3);

        Vector2 velocity = meteor.GetComponent<Rigidbody2D>().linearVelocity;
        Assert.Less(velocity.y, 0f, "Thiên thạch vẫn phải rơi xuống");
        Assert.Greater(velocity.x, 0f, "Gió phải (+1) đẩy thiên thạch sang phải");
        Assert.AreEqual(ratio, velocity.x / -velocity.y, 0.01f, "Tốc độ ngang / tốc độ rơi = tỉ lệ gió");
        Assert.AreEqual(ratio, meteor.WindRatio, 0.0001f);

        Object.Destroy(meteor.gameObject);
    }

    [UnityTest]
    public IEnumerator Meteor_StillHitsShipInsideOldRange()
    {
        yield return LoadGame();

        MeteorSpawner spawner = Spawner;
        MeteorMovement meteor = null;
        yield return SpawnOne(ChapterManager.GetWindRatio(25f, -1), m => meteor = m);

        float lastX = meteor.transform.position.x;
        float timeout = Time.realtimeSinceStartup + 25f;
        while (meteor != null && Time.realtimeSinceStartup < timeout)
        {
            lastX = meteor.transform.position.x;
            yield return null;
        }

        Assert.IsTrue(meteor == null, "Thiên thạch phải chạm tàu trong 25 s");
        const float bigMeteorRadius = 1.5f;
        Assert.That(lastX, Is.InRange(spawner.minX - bigMeteorRadius, spawner.maxX + bigMeteorRadius), "Chỗ chạm tàu phải nằm trong khoảng cũ");
        Assert.AreEqual(0, spawner.CurrentMeteorCount, "Wave không được treo");
    }

    [UnityTest]
    public IEnumerator SlowTime_HalvesBothComponents()
    {
        yield return LoadGame();

        MeteorMovement meteor = null;
        yield return SpawnOne(ChapterManager.GetWindRatio(25f, 1), m => meteor = m);
        yield return FixedSteps(3);

        Rigidbody2D body = meteor.GetComponent<Rigidbody2D>();
        Vector2 normal = body.linearVelocity;
        Assert.Greater(Mathf.Abs(normal.x), 0f, "Phải đang rơi chéo");

        MeteorMovement.SpeedFactor = 0.5f;
        yield return FixedSteps(2);

        Vector2 slow = body.linearVelocity;
        Assert.AreEqual(0.5f, Mathf.Abs(slow.x) / Mathf.Abs(normal.x), 0.02f, "Làm chậm: tốc độ ngang còn một nửa");
        Assert.AreEqual(0.5f, Mathf.Abs(slow.y) / Mathf.Abs(normal.y), 0.02f, "Làm chậm: tốc độ rơi còn một nửa");

        Object.Destroy(meteor.gameObject);
    }

    [UnityTest]
    public IEnumerator NoWind_FallsStraight()
    {
        yield return LoadGame();

        MeteorMovement meteor = null;
        yield return SpawnOne(0f, m => meteor = m);
        yield return FixedSteps(3);

        Vector2 velocity = meteor.GetComponent<Rigidbody2D>().linearVelocity;
        Assert.AreEqual(0f, velocity.x, "Không gió thì rơi thẳng");
        Assert.Less(velocity.y, 0f);

        Object.Destroy(meteor.gameObject);
    }

    [UnityTest]
    public IEnumerator Drone_HitsDiagonalMeteor()
    {
        yield return LoadGame();

        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog — chạy Tools > Chumn UI > Apply All UI Style");
        CoinManager.Instance.AddCoins(1000);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Drone), "Mua Drone");
        int coins = CoinManager.Instance.CurrentCoins;

        MeteorMovement meteor = null;
        yield return SpawnOne(ChapterManager.GetWindRatio(25f, 1), m => meteor = m);
        MeteorHealth health = meteor.GetComponent<MeteorHealth>();
        int startHealth = health.CurrentHealth;

        yield return WaitUntilOr(() => CoinManager.Instance.CurrentCoins > coins || (health != null && health.CurrentHealth < startHealth), 6f);

        bool hit = CoinManager.Instance.CurrentCoins > coins || (health != null && health.CurrentHealth < startHealth);
        Assert.IsTrue(hit, "Drone phải bắn trúng thiên thạch rơi chéo trong 6 s");

        if (health != null)
            Object.Destroy(health.gameObject);
    }
}
