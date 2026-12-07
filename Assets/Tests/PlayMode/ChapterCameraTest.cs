using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ChapterCameraTest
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

    [UnityTest]
    public IEnumerator Chapter3_CameraWider_BottomKept_SpawnHigher()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Camera cam = Camera.main;
        float baseSize = cam.orthographicSize;
        float bottom = cam.transform.position.y - baseSize;
        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        float baseMargin = cam.transform.position.y + baseSize - spawner.spawnY;

        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        waves.StopWaves();
        waves.StartWaves(21);
        yield return new WaitForSeconds(ChapterCard.Duration + 0.5f);

        Assert.AreEqual(23f, cam.orthographicSize, 0.01f, "Chương 3 cỡ camera 23 (file chương)");
        Assert.AreEqual(bottom, cam.transform.position.y - cam.orthographicSize, 0.05f, "Mép dưới giữ nguyên → tàu vẫn sát đáy");
        Assert.AreEqual(cam.transform.position.y + cam.orthographicSize - baseMargin, spawner.spawnY, 0.05f, "Sinh cách đỉnh như chương 1");
        Assert.Greater(spawner.spawnY, 13.8f + 4f, "Thiên thạch rơi xa hơn chương 1");

        Bounds view = new Bounds(cam.transform.position, new Vector3(cam.orthographicSize * 2f * cam.aspect, cam.orthographicSize * 2f, 100f));
        SpriteRenderer background = GameObject.Find("Background").GetComponent<SpriteRenderer>();
        Assert.LessOrEqual(background.bounds.min.x, view.min.x + 0.05f, "Nền phủ mép trái");
        Assert.GreaterOrEqual(background.bounds.max.x, view.max.x - 0.05f, "Nền phủ mép phải");
        Assert.LessOrEqual(background.bounds.min.y, view.min.y + 0.05f, "Nền phủ mép dưới");
        Assert.GreaterOrEqual(background.bounds.max.y, view.max.y - 0.05f, "Nền phủ mép trên");

        float y = cam.transform.position.y;
        CameraShake.Instance.Shake(0.2f, 0.3f);
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(y, cam.transform.position.y, 0.01f);
    }
}
