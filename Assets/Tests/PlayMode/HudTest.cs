using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class HudTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Style HUD rồi thử lại";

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
    }

    private static Transform Canvas()
    {
        return Object.FindFirstObjectByType<PlanetHealthUI>().transform;
    }

    [UnityTest]
    public IEnumerator WaveTitle_ShowsInCenter_ThenHides()
    {
        yield return LoadGame();

        WaveAnnouncementUI ui = Object.FindFirstObjectByType<WaveAnnouncementUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(ui, "Scene thiếu WaveAnnouncementUI");
        Assert.IsTrue(ui.gameObject.activeInHierarchy, "Object WaveAnnouncement đang TẮT → chữ WAVE không bao giờ hiện" + SetupHint);

        TMP_Text title = ui.announcementText;
        Transform subtitleTransform = title.transform.Find("WaveSubtitle");
        Transform bandTransform = Canvas().Find("WaveBanner");
        Assert.IsNotNull(subtitleTransform, "Thiếu dòng phụ WaveSubtitle" + SetupHint);
        Assert.IsNotNull(bandTransform, "Thiếu dải tối WaveBanner" + SetupHint);
        TMP_Text subtitle = subtitleTransform.GetComponent<TMP_Text>();
        CanvasGroup band = bandTransform.GetComponent<CanvasGroup>();

        yield return new WaitForSeconds(0.6f);

        Assert.IsTrue(title.enabled, "Chữ WAVE 1 phải đang hiện");
        Assert.AreEqual(Loc.Format("wave.title", 1), title.text);
        Assert.Greater(title.rectTransform.localScale.x, 0.5f, "Chữ phải đang to");
        Assert.AreEqual(new Vector2(0.5f, 0.5f), title.rectTransform.anchorMin, "Chữ neo giữa màn hình");
        Assert.Less(title.rectTransform.anchoredPosition.magnitude, 300f, "Chữ phải ở gần giữa màn hình");
        Assert.IsTrue(subtitle.enabled);
        Assert.AreEqual(Loc.Get("wave.ready"), subtitle.text);
        Assert.Greater(band.alpha, 0.5f, "Dải tối phải đang hiện");

        yield return new WaitForSeconds(1.4f);

        Assert.IsFalse(title.enabled, "Chữ WAVE phải tắt sau 1.5s");
        Assert.IsFalse(subtitle.enabled);
        Assert.AreEqual(0f, band.alpha, 0.001f);
    }

    [UnityTest]
    public IEnumerator ShipHpBar_Red_TrailLagsThenFollows()
    {
        yield return LoadGame();

        Transform hp = Canvas().Find("HPBackground");
        Assert.IsNotNull(hp, "Canvas thiếu HPBackground");
        Assert.IsNotNull(hp.Find("ShipIcon"), "Thiếu icon máy bay" + SetupHint);
        Transform trailTransform = hp.Find("HPTrail");
        Assert.IsNotNull(trailTransform, "Thiếu vệt trắng HPTrail" + SetupHint);

        Image fill = hp.Find("HPFill").GetComponent<Image>();
        Image trail = trailTransform.GetComponent<Image>();
        yield return null;

        Object.FindFirstObjectByType<PlanetHealth>().TakeDamage(30);
        yield return null;
        yield return null;

        Assert.AreEqual(0.7f, fill.fillAmount, 0.01f);
        Assert.AreEqual(HealthBarStyle.ShipFillColor, fill.color, "Thanh máu luôn đỏ (70% máu: chưa nhấp nháy)");
        Assert.Greater(trail.fillAmount, 0.95f, "Vệt trắng phải đứng lại một chút cho thấy phần máu vừa mất");

        yield return new WaitForSecondsRealtime(1.2f);

        Assert.AreEqual(0.7f, trail.fillAmount, 0.01f, "Vệt trắng phải tụt về bằng thanh máu");
    }

    [UnityTest]
    public IEnumerator Backgrounds_CoverWideScreen_21by9()
    {
        yield return LoadGame();
        yield return null;

        Camera cam = Camera.main;
        cam.aspect = 2560f / 1080f;
        yield return null;
        yield return null;

        BackgroundManager manager = Object.FindFirstObjectByType<BackgroundManager>();
        SpriteRenderer strip = manager.Background;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float left = cam.transform.position.x - halfWidth;
        float right = cam.transform.position.x + halfWidth;

        Assert.AreEqual(SpriteDrawMode.Tiled, strip.drawMode, "Nền phải là 1 tấm Tiled" + ChapterHint);
        Assert.IsNull(GameObject.Find("Background 2"), "Không còn tấm nền thứ 2" + ChapterHint);
        float tileWidth = strip.bounds.size.x / BackgroundManager.TileCount;
        Assert.GreaterOrEqual(tileWidth, 2f * halfWidth - 0.01f, "Mỗi ảnh nền phải rộng ít nhất bằng màn 21:9");

        float step = tileWidth / 37f;
        for (int i = 0; i < 45; i++)
        {
            manager.Scroll(step);
            Bounds b = strip.bounds;
            Assert.LessOrEqual(b.min.x, left, "Lộ dải màu bên trái (bước " + i + ")");
            Assert.GreaterOrEqual(b.max.x, right, "Lộ dải màu bên phải (bước " + i + ")");
        }

        cam.ResetAspect();
    }

    private const string ChapterHint = " — chạy Tools > Chumn Chapter > Setup Chapters rồi thử lại";

    [UnityTest]
    public IEnumerator TopHud_LeftAndRight_SameCenterLine()
    {
        yield return LoadGame();

        Transform canvas = Canvas();
        Rect hp = ScreenRect(canvas.Find("HPBackground"));
        Rect coin = ScreenRect(canvas.Find("CoinHUD"));
        Rect pause = ScreenRect(canvas.Find("PauseButton"));
        Rect shipIcon = ScreenRect(canvas.Find("HPBackground/ShipIcon"));
        float unit = Screen.height / 1080f;

        Assert.AreEqual(coin.center.y, hp.center.y, 2f * unit, "Thanh máu lệch dọc so với ô coin" + SetupHint);
        Assert.AreEqual(coin.center.y, pause.center.y, 2f * unit, "Nút II lệch dọc so với ô coin" + SetupHint);
        Assert.AreEqual(shipIcon.xMin, Screen.width - pause.xMax, 4f * unit, "Cách mép trái / phải không đều" + SetupHint);
    }

    private static Rect ScreenRect(Transform t)
    {
        Assert.IsNotNull(t, "Thiếu object HUD" + SetupHint);
        var corners = new Vector3[4];
        ((RectTransform)t).GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    [UnityTest]
    public IEnumerator CoinPill_IconInsideCap_NumberCenteredInBar()
    {
        yield return LoadGame();

        RectTransform pill = Canvas().Find("CoinHUD") as RectTransform;
        RectTransform icon = pill.Find("CoinIcon") as RectTransform;
        TMP_Text value = pill.Find("CoinValue").GetComponent<TMP_Text>();
        float cap = pill.rect.height * 0.5f;

        float iconLeft = icon.rect.xMin + icon.anchoredPosition.x;
        float iconRight = icon.rect.xMax + icon.anchoredPosition.x;
        float valueLeft = value.rectTransform.rect.xMin + value.rectTransform.anchoredPosition.x;
        float valueRight = value.rectTransform.rect.xMax + value.rectTransform.anchoredPosition.x;

        Assert.GreaterOrEqual(iconLeft - pill.rect.xMin, cap, "Icon coin đè lên đầu tròn bên trái" + ApplyAllHint);
        Assert.AreEqual(TextAlignmentOptions.Midline, value.alignment, "Số coin phải căn giữa thanh" + ApplyAllHint);
        Assert.That(valueLeft - iconRight, Is.InRange(4f, 16f), "Ô số bắt đầu ngay sau icon" + ApplyAllHint);
        Assert.That(pill.rect.xMax - cap - valueRight, Is.InRange(-0.5f, 4f), "Ô số kéo tới đầu tròn bên phải" + ApplyAllHint);
        Assert.LessOrEqual(valueRight, pill.rect.xMax - cap + 0.5f, "Số coin chạm viền phải" + ApplyAllHint);
    }

    [UnityTest]
    public IEnumerator Backgrounds_DimmedForHudContrast()
    {
        yield return LoadGame();
        yield return null;

        BackgroundManager manager = Object.FindFirstObjectByType<BackgroundManager>();
        Assert.IsNotNull(manager, "Scene thiếu BackgroundManager");

        Color tint = manager.Tint;
        Assert.LessOrEqual(Mathf.Max(tint.r, tint.g, tint.b), 0.75f, "Nền phải được làm tối để HUD / meteor dễ nhìn");
        Assert.AreEqual(tint, manager.Background.color, "Background chưa được tô tối");
    }

    [UnityTest]
    public IEnumerator BossBar_Styled()
    {
        yield return LoadGame();

        Transform bar = Canvas().Find("BossHPBackground");
        Assert.IsNotNull(bar, "Canvas thiếu BossHPBackground (Tools > Chumn Boss > Setup Boss)");
        Assert.IsNotNull(bar.GetComponent<HealthBarTrail>(), "Thanh Boss thiếu HealthBarTrail" + SetupHint);
        Assert.IsNotNull(bar.Find("BossHPTrail"), "Thiếu vệt trắng BossHPTrail" + SetupHint);
        Assert.IsNotNull(bar.Find("BossIcon"), "Thiếu icon Boss" + SetupHint);

        Transform name = bar.Find("BossName");
        Assert.IsNotNull(name, "Thiếu chữ BOSS" + SetupHint);
        Assert.AreEqual("BOSS", name.GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator LowHealthVignette_ShowsAtOrBelow30Percent()
    {
        yield return LoadGame();

        Transform first = Canvas().GetChild(0);
        Assert.AreEqual("LowHealthVignette", first.name, "Viền đỏ phải là con đầu tiên của Canvas (vẽ dưới HUD)" + ApplyAllHint);
        Image image = first.GetComponent<Image>();
        Assert.IsFalse(image.raycastTarget, "Viền đỏ không được chặn chuột");

        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>();
        planet.TakeDamage(50);
        yield return null;
        Assert.AreEqual(0f, image.color.a, 0.001f, "50% máu → chưa hiện viền đỏ");

        planet.TakeDamage(25);
        yield return null;
        Assert.GreaterOrEqual(image.color.a, 0.15f - 0.001f, "≤ 30% máu → viền đỏ phải hiện");
    }

    [UnityTest]
    public IEnumerator CoinFly_RealCoinsImmediate_HudCatchesUp()
    {
        yield return LoadGame();

        int before = CoinManager.Instance.CurrentCoins;
        CoinManager.Instance.AddCoins(10);
        CoinFlyEffect.Spawn(Vector3.zero, 10);
        Assert.AreEqual(before + 10, CoinManager.Instance.CurrentCoins, "Coin thật phải cộng ngay (Shop đọc đúng)");

        yield return new WaitForSecondsRealtime(0.8f);

        Assert.AreEqual(CoinHudDisplay.FormatCoins(CoinManager.Instance.CurrentCoins), CoinLabel().text, "Số trên HUD phải bằng coin thật sau khi bay xong");
    }

    [UnityTest]
    public IEnumerator HudCoins_NeverExceedReal_WhenSpendingMidFlight()
    {
        yield return LoadGame();

        CoinManager.Instance.AddCoins(100);
        CoinFlyEffect.Spawn(Vector3.zero, 100);
        yield return null;
        Assert.IsTrue(CoinManager.Instance.SpendCoins(100));

        float end = Time.realtimeSinceStartup + 0.8f;
        while (Time.realtimeSinceStartup < end)
        {
            yield return null;
            Assert.LessOrEqual(ParseCoins(CoinLabel().text), CoinManager.Instance.CurrentCoins, "HUD hiện nhiều coin hơn thật");
        }

        Assert.AreEqual(CoinManager.Instance.CurrentCoins, ParseCoins(CoinLabel().text));
    }

    [UnityTest]
    public IEnumerator CoinFly_FinishesWhilePaused()
    {
        yield return LoadGame();

        CoinManager.Instance.AddCoins(20);
        CoinFlyEffect.Spawn(Vector3.zero, 20);
        Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(0.8f);

        Assert.IsNull(GameObject.Find("CoinFly"), "Đồng coin phải bay xong cả khi game dừng (Shop mở)");
        Assert.AreEqual(CoinHudDisplay.FormatCoins(CoinManager.Instance.CurrentCoins), CoinLabel().text);
    }

    private static TMP_Text CoinLabel()
    {
        Transform value = Canvas().Find("CoinHUD/CoinValue");
        Assert.IsNotNull(value, "Thiếu CoinHUD/CoinValue" + ApplyAllHint);
        return value.GetComponent<TMP_Text>();
    }

    private static int ParseCoins(string text)
    {
        return int.Parse(text, System.Globalization.NumberStyles.AllowThousands, System.Globalization.CultureInfo.InvariantCulture);
    }

    private const string ApplyAllHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";

    private static IEnumerator LoadGameStopped()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        yield return LoadGame();
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    [UnityTest]
    public IEnumerator ComboText_ShowsAndFades()
    {
        yield return LoadGameStopped();
        ComboUI ui = Object.FindAnyObjectByType<ComboUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(ui, "HUD thiếu ComboUI" + SetupHint);
        Assert.IsTrue(ui.transform.IsChildOf(Canvas().Find("WaveHUD")), "Chữ combo nằm trong WaveHUD (dưới bộ đếm Wave)" + SetupHint);
        TMP_Text label = ui.GetComponent<TMP_Text>();
        Assert.IsNotNull(label);
        Assert.AreEqual(0f, label.alpha, 0.01f, "Chưa có combo → ẩn");

        CoinManager.Instance.AddCoins(1000);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Combo));

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        for (int i = 0; i < 2; i++)
            Object.Instantiate(spawner.normalMeteorPrefab, new Vector3(-6f + i * 3f, 12f, 0f), Quaternion.identity).GetComponent<MeteorHealth>().TakeDamage(9999);
        yield return null;
        yield return null;

        Assert.AreEqual(Loc.Format("hud.combo", 2, "1"), label.text);
        Assert.AreEqual(1f, label.alpha, 0.01f, "Combo ≥ 2 → hiện");

        yield return new WaitForSeconds(ComboTracker.HoldTime + ComboUI.FadeTime + 0.3f);
        Assert.AreEqual(0f, label.alpha, 0.01f, "Mất combo → mờ hẳn");
        GameSave.ClearAll();
    }

    [UnityTest]
    public IEnumerator DoublerBadge_ShowsCountdown()
    {
        yield return LoadGameStopped();
        CoinDoublerUI ui = Object.FindAnyObjectByType<CoinDoublerUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(ui, "HUD thiếu CoinDoublerUI" + SetupHint);
        Assert.IsTrue(ui.transform.IsChildOf(Canvas().Find("CoinHUD")), "Ô x2 nằm cạnh ô coin" + SetupHint);
        CanvasGroup group = ui.GetComponent<CanvasGroup>();
        TMP_Text label = ui.GetComponentInChildren<TMP_Text>(true);
        Assert.IsNotNull(group);
        Assert.IsNotNull(label);
        Assert.AreEqual(0f, group.alpha, 0.01f, "Chưa có x2 → ẩn");

        CoinDoubler.Instance.Activate();
        yield return null;
        Assert.AreEqual(1f, group.alpha, 0.01f);
        Assert.AreEqual(Loc.Format("hud.doubler", 10), label.text);
        Assert.IsTrue(label.isActiveAndEnabled, "Chữ đếm giây phải bật, không thì ô trống" + SetupHint);
        label.ForceMeshUpdate();
        Assert.Greater(label.textInfo.characterCount, 0);
        Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width - 16f, "Chữ vừa ô" + SetupHint);

        yield return new WaitForSeconds(CoinDoubler.Duration + 0.2f);
        Assert.AreEqual(0f, group.alpha, 0.01f, "Hết 10 giây → ẩn");
        GameSave.ClearAll();
    }
}
