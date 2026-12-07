using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PixelTrailTest
{
    [TearDown]
    public void TearDown()
    {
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

    private static int EmberContainers()
    {
        return Object.FindObjectsByType<Transform>().Count(t => t.parent == null && t.name.EndsWith("_Embers"));
    }

    [UnityTest]
    public IEnumerator FireMeteor_LeavesPixelEmbers()
    {
        yield return LoadGame();
        MeteorSpawner spawner = Spawner;
        spawner.SetLook(Color.white, Color.white, true);
        spawner.SetMeteorCount(1);
        spawner.SpawnExtra(spawner.smallMeteorPrefab, 11, 0f, 1f, 0.1f, 1f, Color.red);

        yield return new WaitForSeconds(0.6f);

        PixelEmberTrail trail = Object.FindAnyObjectByType<PixelEmberTrail>();
        Assert.IsNotNull(trail, "Thiên thạch có vệt lửa phải có PixelEmberTrail");
        Assert.Greater(trail.LiveEmbers, 0, "Đang rơi phải có ô lửa phía sau");

        foreach (SpriteRenderer ember in trail.Container.GetComponentsInChildren<SpriteRenderer>())
            Assert.AreEqual(FilterMode.Point, ember.sprite.texture.filterMode, "Ô lửa là pixel");

        GameObject container = trail.Container.gameObject;
        Object.Destroy(trail.gameObject);
        yield return null;
        yield return null;

        Assert.IsTrue(container == null, "Thiên thạch mất → các ô lửa mất theo");
    }

    [UnityTest]
    public IEnumerator BossFireTrail_EmbersStaySmall()
    {
        yield return LoadGame();
        MeteorSpawner spawner = Spawner;
        spawner.SetLook(Color.white, Color.white, true);
        spawner.SetMeteorCount(1);
        spawner.SpawnExtra(spawner.BossMeteorPrefab, 15, 0f, 1f, 0.1f, 1f, Color.red);

        yield return new WaitForSeconds(0.5f);

        PixelEmberTrail trail = Object.FindAnyObjectByType<PixelEmberTrail>();
        Assert.IsNotNull(trail, "Boss chương 2 có vệt lửa");

        float maxSize = PixelEmberTrail.MaxEmberCells * PixelWorld.CellSize + 0.001f;
        float minOffset = float.MaxValue, maxOffset = float.MinValue;
        int maxAlive = 0;
        float end = Time.time + 1f;
        while (Time.time < end)
        {
            Assert.IsTrue(trail != null, "Boss còn rơi trong lúc theo dõi");
            SpriteRenderer[] embers = trail.Container.GetComponentsInChildren<SpriteRenderer>();
            maxAlive = Mathf.Max(maxAlive, embers.Length);
            float bossX = trail.transform.position.x;
            foreach (SpriteRenderer ember in embers)
            {
                Assert.LessOrEqual(ember.bounds.size.x, maxSize, "Ô lửa không được to hơn " + PixelEmberTrail.MaxEmberCells + " ô chuẩn");
                float offset = ember.bounds.center.x - bossX;
                minOffset = Mathf.Min(minOffset, offset);
                maxOffset = Mathf.Max(maxOffset, offset);
            }

            yield return null;
        }

        Assert.Greater(maxAlive, 1, "Vệt Boss gồm nhiều ô lửa nhỏ");
        Assert.Greater(maxOffset - minOffset, 1f, "Ô lửa rải ngang theo bề rộng Boss, không dồn 1 cột");
    }

    [UnityTest]
    public IEnumerator ManyMeteors_NoOrphanEmbers()
    {
        yield return LoadGame();
        MeteorSpawner spawner = Spawner;
        spawner.SetLook(Color.white, Color.white, true);
        spawner.SetMeteorCount(20);

        for (int i = 0; i < 20; i++)
            spawner.SpawnExtra(spawner.smallMeteorPrefab, 11, -14f + i * 1.4f, 1.3f, 0.1f, 1f, Color.red);

        float timeout = Time.realtimeSinceStartup + 25f;
        while (spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(0, spawner.CurrentMeteorCount, "20 thiên thạch phải chạm tàu hết");
        yield return null;
        yield return null;

        Assert.AreEqual(0, EmberContainers(), "Không còn ô lửa mồ côi sau khi thiên thạch hết");
    }

    [UnityTest]
    public IEnumerator Missile_HasPixelSmokeTrail()
    {
        yield return LoadGame();

        HomingMissile missile = HomingMissile.Spawn(Vector3.zero, null, 0, null);
        Assert.IsNotNull(missile.GetComponent<PixelEmberTrail>(), "Tên lửa có vệt khói pixel");
        Object.Destroy(missile.gameObject);
    }
}
