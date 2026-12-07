using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class VolcanoStoneTest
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

    private static IEnumerator WaitForMeteor(System.Action<MeteorMovement> found, MeteorMovement except = null)
    {
        MeteorMovement meteor = null;
        float timeout = Time.realtimeSinceStartup + 3f;
        while (meteor == null && Time.realtimeSinceStartup < timeout)
        {
            foreach (MeteorMovement m in Object.FindObjectsByType<MeteorMovement>())
            {
                if (m != except)
                    meteor = m;
            }

            yield return null;
        }

        Assert.IsNotNull(meteor, "Không thấy đá sinh ra");
        found(meteor);
    }

    private static IEnumerator FixedSteps(int count)
    {
        for (int i = 0; i < count; i++)
            yield return new WaitForFixedUpdate();
    }

    [UnityTest]
    public IEnumerator SpawnExtra_StoneFallsFasterAtLandingX()
    {
        yield return LoadGame();
        MeteorSpawner spawner = Spawner;

        spawner.SetMeteorCount(2);
        spawner.SpawnExtra(spawner.smallMeteorPrefab, 21, -5f, 1f, 0.1f, 1f, VolcanoEruptions.WarningColor);
        MeteorMovement normal = null;
        yield return WaitForMeteor(m => normal = m);

        spawner.SpawnExtra(spawner.smallMeteorPrefab, 21, 5f, VolcanoEruptions.StoneSpeedMultiplier, 0.1f, VolcanoEruptions.WarningScale, VolcanoEruptions.WarningColor);
        MeteorMovement stone = null;
        yield return WaitForMeteor(m => stone = m, normal);
        yield return FixedSteps(3);

        Assert.AreEqual(VolcanoEruptions.StoneSpeedMultiplier, stone.SpeedBonus, 0.0001f);
        float vNormal = Mathf.Abs(normal.GetComponent<Rigidbody2D>().linearVelocity.y);
        float vStone = Mathf.Abs(stone.GetComponent<Rigidbody2D>().linearVelocity.y);
        Assert.AreEqual(VolcanoEruptions.StoneSpeedMultiplier, vStone / vNormal, 0.02f, "Đá nhanh hơn thiên thạch Small cùng Wave");

        Object.Destroy(normal.gameObject);
        spawner.SetMeteorCount(1);

        float lastX = stone.transform.position.x;
        float timeout = Time.realtimeSinceStartup + 20f;
        while (stone != null && Time.realtimeSinceStartup < timeout)
        {
            lastX = stone.transform.position.x;
            yield return null;
        }

        Assert.IsTrue(stone == null, "Đá phải chạm tàu");
        Assert.AreEqual(5f, lastX, 1.5f, "Đá chạm gần chỗ đã chọn");
        Assert.AreEqual(0, spawner.CurrentMeteorCount, "Đá đi qua OnMeteorDestroyed như thiên thạch thường");
    }

    [UnityTest]
    public IEnumerator SlowTime_SlowsStones()
    {
        yield return LoadGame();
        MeteorSpawner spawner = Spawner;
        spawner.SetMeteorCount(1);
        spawner.SpawnExtra(spawner.smallMeteorPrefab, 21, 0f, VolcanoEruptions.StoneSpeedMultiplier, 0.1f, 2f, VolcanoEruptions.WarningColor);

        MeteorMovement stone = null;
        yield return WaitForMeteor(m => stone = m);
        yield return FixedSteps(3);

        Rigidbody2D body = stone.GetComponent<Rigidbody2D>();
        float before = Mathf.Abs(body.linearVelocity.y);

        MeteorMovement.SpeedFactor = 0.5f;
        yield return FixedSteps(2);

        Assert.AreEqual(0.5f, Mathf.Abs(body.linearVelocity.y) / before, 0.02f, "Làm chậm có tác dụng với đá");
        Object.Destroy(stone.gameObject);
    }

    [UnityTest]
    public IEnumerator StopSpawning_CancelsPendingStone()
    {
        yield return LoadGame();
        MeteorSpawner spawner = Spawner;
        spawner.SetMeteorCount(1);
        spawner.SpawnExtra(spawner.smallMeteorPrefab, 21, 0f, 1.3f, 1f, 2f, VolcanoEruptions.WarningColor);

        spawner.StopSpawning();
        yield return new WaitForSeconds(1.5f);

        Assert.AreEqual(0, Object.FindObjectsByType<MeteorHealth>().Length, "Dừng sinh thì đá đang chờ cảnh báo không rơi nữa");
    }

    [UnityTest]
    public IEnumerator WarningMarker_UsesColor()
    {
        yield return LoadGame();

        WarningMarker.Spawn(new Vector3(0f, 10f, 0f), 0.5f, 2f, Color.red);
        yield return null;

        TextMeshPro marker = GameObject.Find("WarningMarker").GetComponent<TextMeshPro>();
        Assert.AreEqual(1f, marker.color.r, 0.001f);
        Assert.AreEqual(0f, marker.color.g, 0.001f, "Dấu cảnh báo dùng đúng màu truyền vào");
        Assert.AreEqual(0f, marker.color.b, 0.001f);
    }
}
