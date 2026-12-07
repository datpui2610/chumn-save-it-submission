using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ChapterProgressBarTest
{
    private const string SetupHint = " — chạy Tools > Chumn UI > Setup Chapter Progress Bar rồi thử lại";

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Bar_ShowsChapterAndWave_AndFillsAsMeteorsDie()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        ChapterProgressUI bar = Object.FindAnyObjectByType<ChapterProgressUI>();
        Assert.IsNotNull(bar, "Thiếu thanh chương" + SetupHint);
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();

        float timeout = 10f;
        while (waves.TotalMeteorCount <= 0 && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        yield return null;
        Assert.AreEqual(1f, bar.GetComponent<CanvasGroup>().alpha, "Đang chơi thì thanh hiện");
        TMP_Text chapter = bar.transform.Find("ChapterLabel").GetComponent<TMP_Text>();
        TMP_Text count = bar.transform.Find("ChapterCount").GetComponent<TMP_Text>();
        Assert.AreEqual(Loc.Format("chapter.number", 1), chapter.text);
        Assert.AreEqual("1/10", count.text);
        Assert.Less(bar.DisplayedProgress, 0.01f, "Đầu chương thanh gần như trống");

        MeteorHealth meteor = null;
        timeout = 8f;
        while ((meteor = Object.FindAnyObjectByType<MeteorHealth>()) == null && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }
        Assert.IsNotNull(meteor);

        meteor.TakeDamage(999);
        yield return new WaitForSeconds(0.6f);

        float expected = ChapterProgressUI.GetProgress(1, 1, 10, waves.TotalMeteorCount, waves.CurrentMeteorCount);
        Assert.Greater(expected, 0f);
        Assert.AreEqual(expected, bar.DisplayedProgress, 0.01f, "Thanh nhích lên theo số thiên thạch đã phá");

        int shownMarkers = 0;
        foreach (Transform child in bar.transform.Find("ChapterBar/ChapterMarkers"))
            if (child.name == "BossMarker" && child.gameObject.activeSelf) shownMarkers++;
        Assert.AreEqual(2, shownMarkers, "Dấu Boss ở đợt 5 và 10");
    }

    [UnityTest]
    public IEnumerator BossMeteor_GrowsWhenBossIsNear()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        ChapterProgressUI bar = Object.FindAnyObjectByType<ChapterProgressUI>();
        Assert.IsNotNull(bar, "Thiếu thanh chương" + SetupHint);
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        waves.MarkTestRun();

        yield return new WaitUntil(() => waves.TotalMeteorCount > 0);
        yield return null;
        Transform marker = bar.transform.Find("ChapterBar/ChapterMarkers").GetChild(0);
        Image image = marker.GetComponent<Image>();
        Assert.IsNotNull(image.sprite, "Dấu Boss phải là hình thiên thạch Boss");
        Assert.AreEqual(ChapterProgressUI.FarScale, marker.localScale.x, 0.01f, "Đợt 1: Boss còn xa → nhỏ");

        waves.StopWaves();
        waves.StartWaves(4);
        yield return new WaitUntil(() => waves.TotalMeteorCount > 0 && waves.CurrentWave == 4);
        yield return null;
        Assert.Greater(marker.localScale.x, ChapterProgressUI.FarScale + 0.05f, "Đợt 4: sắp tới Boss → cục thiên thạch to lên");
        Assert.AreEqual(1f, image.color.a, 0.01f);

        ShopManager shop = Object.FindAnyObjectByType<ShopManager>();
        shop.OpenShop();
        yield return null;
        Assert.AreEqual(0f, bar.GetComponent<CanvasGroup>().alpha, 0.01f, "Mở Shop thì thanh ẩn như chữ ĐỢT");
        shop.CloseShop();
    }

    [UnityTest]
    public IEnumerator Bar_SmallerThanBossBar_AndClearOfWarningMarks()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        ChapterProgressUI bar = Object.FindAnyObjectByType<ChapterProgressUI>();
        Assert.IsNotNull(bar, "Thiếu thanh chương" + SetupHint);
        RectTransform plate = (RectTransform)bar.transform;
        RectTransform canvas = (RectTransform)plate.parent;
        RectTransform boss = (RectTransform)canvas.Find("BossHPBackground");
        RectTransform track = (RectTransform)plate.Find("ChapterBar");

        Assert.Less(plate.sizeDelta.x, boss.sizeDelta.x, "Thanh chương không được rộng hơn thanh Boss");
        Assert.LessOrEqual(track.sizeDelta.y, boss.sizeDelta.y, "Thanh chương không được dày hơn thanh Boss");

        Vector3[] corners = new Vector3[4];
        plate.GetWorldCorners(corners);
        float barBottom = corners[0].y;

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        yield return new WaitUntil(() => waves.TotalMeteorCount > 0);
        CanvasGroup group = bar.GetComponent<CanvasGroup>();

        foreach (WarningMarker m in Object.FindObjectsByType<WarningMarker>())
            Object.Destroy(m.gameObject);
        yield return null;

        WarningMarker.Spawn(new Vector3(0f, spawner.spawnY, 0f), 5f, 1f);
        yield return null;
        WarningMarker normal = Object.FindAnyObjectByType<WarningMarker>();
        normal.transform.localScale = Vector3.one * WarningMarker.GetScale(1f, 1f);
        Rect mark = normal.GetScreenRect(Camera.main);
        Assert.Less(mark.yMax, barBottom, "Dấu ! thường bị thanh chương che");
        Assert.IsFalse(bar.IsWarningUnderBar());
        Assert.AreEqual(1f, group.alpha, 0.01f, "Dấu ! thường không làm thanh mờ");
        Object.Destroy(normal.gameObject);
        yield return null;

        WarningMarker.Spawn(new Vector3(0f, spawner.spawnY, 0f), 5f, MeteorSpawner.BossWarningScale);
        yield return null;
        yield return null;
        Assert.IsTrue(bar.IsWarningUnderBar(), "Dấu ! Boss (to gấp 2,5) cao tới mép trên");
        Assert.LessOrEqual(group.alpha, ChapterProgressUI.UnderWarningAlpha + 0.01f, "Dấu ! Boss nằm dưới thanh → thanh mờ để thấy dấu");

        foreach (WarningMarker m in Object.FindObjectsByType<WarningMarker>())
            Object.Destroy(m.gameObject);
        yield return null;
        yield return null;
        Assert.AreEqual(1f, group.alpha, 0.01f, "Hết dấu ! thì thanh hiện lại");
    }
}
