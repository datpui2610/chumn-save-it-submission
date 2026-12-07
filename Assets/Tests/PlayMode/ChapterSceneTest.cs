using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ChapterSceneTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn Chapter > Setup Chapters rồi Tools > Chumn UI > Style Pause + Game Over";

    private bool hadBestWave;
    private int savedBestWave;
    private int menuLoads;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        menuLoads = 0;
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        SceneManager.sceneLoaded += CountMenuLoads;
    }

    [TearDown]
    public void TearDown()
    {
        SceneManager.sceneLoaded -= CountMenuLoads;

        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        Time.timeScale = 1f;
        MeteorMovement.SpeedFactor = 1f;
    }

    private void CountMenuLoads(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
            menuLoads++;
    }

    private static WaveManager Waves => Object.FindAnyObjectByType<WaveManager>();
    private static MeteorSpawner Spawner => Object.FindAnyObjectByType<MeteorSpawner>();
    private static ShopManager Shop => Object.FindAnyObjectByType<ShopManager>();
    private static Transform Canvas => Shop.shopPanel.transform.parent;

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator DirectlyIntoChapter3_BackgroundCoversWholeView()
    {
        ChapterRun.Select(2);
        yield return LoadGame();
        yield return new WaitForSeconds(4f);

        Camera cam = Camera.main;
        SpriteRenderer strip = Object.FindAnyObjectByType<BackgroundManager>().Background;
        Assert.AreEqual(23f, cam.orthographicSize, 0.05f, "Đã vào khung hình chương 3");
        Assert.GreaterOrEqual(strip.bounds.max.y, cam.transform.position.y + cam.orthographicSize - 0.01f, "Hở dải trống phía trên");
        Assert.LessOrEqual(strip.bounds.min.y, cam.transform.position.y - cam.orthographicSize + 0.01f, "Hở dải trống phía dưới");
    }

    private static void StartAt(int wave)
    {
        WaveManager waves = Waves;
        waves.StopWaves();
        waves.startingSpawnInterval = 0.05f;
        waves.minimumSpawnInterval = 0.05f;
        waves.StartWaves(wave);
    }

    private static IEnumerator KillAllMeteors()
    {
        float timeout = Time.realtimeSinceStartup + 15f;
        while (Spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
        {
            foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
                meteor.TakeDamage(999);

            yield return null;
        }

        Assert.AreEqual(0, Spawner.CurrentMeteorCount, "Không giết hết được thiên thạch trong 15 s");
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    private static Button FindButton(Transform root, string label)
    {
        return root.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(b => b.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == label));
    }

    [UnityTest]
    public IEnumerator Scene_IsWired()
    {
        yield return LoadGame();

        ChapterManager chapters = Object.FindAnyObjectByType<ChapterManager>();
        Assert.IsNotNull(chapters, "Scene thiếu ChapterManager" + SetupHint);
        Assert.AreEqual(3, chapters.ChapterCount, "ChapterManager phải có 3 chương" + SetupHint);
        Assert.IsNotNull(Waves.AttachedVolcano, "WaveManager chưa gắn VolcanoEruptions" + SetupHint);
        Assert.IsNotNull(chapters.Card, "ChapterManager chưa gán ChapterCard" + SetupHint);

        Assert.AreSame(chapters, Waves.AttachedChapters, "WaveManager chưa gắn ChapterManager" + SetupHint);
        Assert.IsNotNull(Waves.AttachedVictory, "WaveManager chưa gắn VictoryScreen" + SetupHint);
        Assert.AreSame(Object.FindAnyObjectByType<GameManager>().gameObject, Waves.AttachedVictory.gameObject, "VictoryScreen phải nằm trên object GameManager (PauseManager tìm ở đó)");

        Transform canvas = Canvas;
        Transform card = canvas.Find("ChapterCard");
        Transform victory = canvas.Find("VictoryPanel");
        Assert.IsNotNull(card, "Canvas thiếu ChapterCard" + SetupHint);
        Assert.IsNotNull(victory, "Canvas thiếu VictoryPanel" + SetupHint);
        Assert.AreSame(chapters.Card.transform, card);

        int shop = Shop.shopPanel.transform.GetSiblingIndex();
        Assert.AreEqual(shop - 1, card.GetSiblingIndex(), "ChapterCard phải đứng ngay trước ShopPanel");
        Assert.Less(canvas.Find("GameOverPanel").GetSiblingIndex(), victory.GetSiblingIndex(), "VictoryPanel phải sau GameOverPanel");
        Assert.Less(victory.GetSiblingIndex(), canvas.Find("PausePanel").GetSiblingIndex(), "VictoryPanel phải trước PausePanel");
        Assert.IsFalse(victory.gameObject.activeSelf, "VictoryPanel phải tắt sẵn");
        Assert.AreEqual(0f, card.GetComponent<CanvasGroup>().alpha, 0.001f, "ChapterCard ẩn khi chưa chuyển chương");

        Assert.IsNotNull(Waves.AttachedComplete, "WaveManager chưa gắn ChapterCompleteScreen" + SetupHint);
        Transform complete = canvas.Find("ChapterCompletePanel");
        Assert.IsNotNull(complete, "Canvas thiếu ChapterCompletePanel" + SetupHint);
        Assert.Less(victory.GetSiblingIndex(), complete.GetSiblingIndex(), "ChapterCompletePanel phải sau VictoryPanel");
        Assert.Less(complete.GetSiblingIndex(), canvas.Find("PausePanel").GetSiblingIndex(), "ChapterCompletePanel phải trước PausePanel");
        Assert.IsFalse(complete.gameObject.activeSelf, "ChapterCompletePanel phải tắt sẵn");
        Assert.IsNotNull(Object.FindAnyObjectByType<SkinApplier>(), "Thiếu SkinApplier trên GameManager" + SetupHint);

        Assert.AreEqual(0, Waves.CurrentWindDirection, "Wave 1 (chương 1) không có gió");
    }

    [UnityTest]
    public IEnumerator RealFlow_Chapter2Run_CardThenShopThenWave11()
    {
        ChapterRun.Select(1);
        yield return LoadGame();

        ChapterCard card = Object.FindAnyObjectByType<ChapterManager>().Card;
        Assert.IsNotNull(card, "Chưa có ChapterCard" + SetupHint);
        CanvasGroup group = card.GetComponent<CanvasGroup>();

        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        yield return WaitUntilOr(() => group.alpha > 0.9f, 1.5f);
        Assert.Greater(group.alpha, 0.9f, "Vào chương 2 phải hiện màn chuyển chương");
        Assert.IsTrue(card.GetComponentsInChildren<TMP_Text>().Any(t => t.text == Loc.Get("chapter.2.title")), "Màn chuyển chương ghi tên chương 2");

        yield return WaitUntilOr(() => startedWave == 11, 6f);
        Assert.IsFalse(Shop.IsShopOpen, "0 coin → không mở Shop trước Wave đầu");
        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins, "Không còn coin khởi đầu chương 2");
        Assert.AreEqual(11, startedWave);

        WaveAnnouncementUI ui = Object.FindAnyObjectByType<WaveAnnouncementUI>();
        StringAssert.Contains(Loc.Get("wave.wind_right").Trim('>', ' '), ui.announcementText.transform.Find("WaveSubtitle").GetComponent<TMP_Text>().text, "Chữ WAVE 11 báo gió");
    }

    [UnityTest]
    public IEnumerator RealFlow_Chapter1Complete_Panel()
    {
        ChapterRun.Select(0);
        yield return LoadGame();
        GameObject panel = Canvas.Find("ChapterCompletePanel")?.gameObject;
        Assert.IsNotNull(panel, "Canvas thiếu ChapterCompletePanel" + SetupHint);

        StartAt(10);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => panel.activeSelf, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(panel.activeSelf, "Hết Wave 10 hiện bảng COMPLETE");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsFalse(Shop.IsShopOpen);
        Assert.IsTrue(ChapterProgress.IsCompleted(0));
        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        Assert.IsTrue(texts.Any(t => t.text == Loc.Format("complete.title", 1)), "Tiêu đề");
        Assert.IsTrue(texts.Any(t => t.text.Contains("+") && t.text.Contains("STAR")), "Dòng thưởng STAR");

        Button next = FindButton(panel.transform, Loc.Get("complete.next"));
        Button quit = FindButton(panel.transform, Loc.Get("common.mainmenu"));
        Assert.IsNotNull(next, "Thiếu nút NEXT CHAPTER" + SetupHint);
        Assert.IsNotNull(quit, "Thiếu nút MAIN MENU" + SetupHint);

        CanvasGroup buttons = panel.transform.Find("Buttons").GetComponent<CanvasGroup>();
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.IsFalse(buttons.interactable, "0.5 s: nút chưa bấm được");
        yield return new WaitForSecondsRealtime(0.6f);
        Assert.IsTrue(buttons.interactable, "1.1 s: nút bấm được");
    }

    [UnityTest]
    public IEnumerator RealFlow_Chapter2Complete()
    {
        ChapterRun.Select(1);
        yield return LoadGame();
        GameObject panel = Canvas.Find("ChapterCompletePanel")?.gameObject;
        Assert.IsNotNull(panel, "Canvas thiếu ChapterCompletePanel" + SetupHint);

        StartAt(20);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => panel.activeSelf, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(panel.activeSelf, "Có chương 3 → hết Wave 20 hiện COMPLETE (không còn màn thắng)");
        Assert.IsTrue(panel.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == Loc.Format("complete.title", 2)));
        Assert.IsTrue(ChapterProgress.IsUnlocked(2), "Hoàn thành chương 2 mở chương 3");
    }

    [UnityTest]
    public IEnumerator RealFlow_Chapter3Run_CardShopNoWind()
    {
        ChapterRun.Select(2);
        yield return LoadGame();

        ChapterCard card = Object.FindAnyObjectByType<ChapterManager>().Card;
        CanvasGroup group = card.GetComponent<CanvasGroup>();
        int startedWave = 0;
        Waves.OnWaveStarted += wave => startedWave = wave;

        yield return WaitUntilOr(() => group.alpha > 0.9f, 1.5f);
        Assert.IsTrue(card.GetComponentsInChildren<TMP_Text>().Any(t => t.text == Loc.Get("chapter.3.title")), "Màn chuyển chương ghi tên chương 3");

        yield return WaitUntilOr(() => startedWave == 21, 6f);
        Assert.IsFalse(Shop.IsShopOpen, "0 coin → không mở Shop trước Wave đầu");
        Assert.AreEqual(0, CoinManager.Instance.CurrentCoins, "Không còn coin khởi đầu chương 3");
        Assert.AreEqual(21, startedWave);
        Assert.AreEqual(0, Waves.CurrentWindDirection, "Chương 3 không gió");

        WaveAnnouncementUI ui = Object.FindAnyObjectByType<WaveAnnouncementUI>();
        Assert.AreEqual(Loc.Get("wave.ready"), ui.announcementText.transform.Find("WaveSubtitle").GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator RealFlow_VictoryPanelAndMainMenu()
    {
        ChapterRun.Select(2);
        yield return LoadGame();
        GameObject victory = Canvas.Find("VictoryPanel")?.gameObject;
        Assert.IsNotNull(victory, "Canvas thiếu VictoryPanel" + SetupHint);

        StartAt(30);
        yield return KillAllMeteors();
        yield return WaitUntilOr(() => victory.activeSelf, Waves.delayBetweenWaves + 1f);

        Assert.IsTrue(victory.activeSelf, "Hết Wave 20 phải hiện bảng thắng");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(victory.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == Loc.Get("victory.title")), "Tiêu đề màn thắng");

        Button keepPlaying = FindButton(victory.transform, Loc.Get("victory.keepplaying"));
        Button mainMenu = FindButton(victory.transform, Loc.Get("common.mainmenu"));
        Assert.IsNotNull(keepPlaying, "Thiếu nút KEEP PLAYING" + SetupHint);
        Assert.IsNotNull(mainMenu, "Thiếu nút MAIN MENU" + SetupHint);

        Transform buttonRow = victory.transform.Find("Buttons");
        Assert.IsNotNull(buttonRow, "VictoryPanel thiếu nhóm nút Buttons" + SetupHint);
        CanvasGroup buttons = buttonRow.GetComponent<CanvasGroup>();
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.IsFalse(buttons.interactable, "0.5 s: nút chưa bấm được");
        yield return new WaitForSecondsRealtime(0.6f);
        Assert.IsTrue(buttons.interactable, "1.1 s: nút bấm được");

        mainMenu.onClick.Invoke();
        mainMenu.onClick.Invoke();

        float timeout = Time.realtimeSinceStartup + 5f;
        while (SceneFader.IsBusy && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(1, menuLoads, "Bấm đúp MAIN MENU chỉ được load 1 lần");
        Assert.AreEqual(1f, Time.timeScale, "Về MainMenu thời gian phải chạy");
    }

    [UnityTest]
    public IEnumerator Texts_FitBoxes_AndHaveAllGlyphs()
    {
        yield return LoadGame();
        Waves.StopWaves();

        Transform victory = Canvas.Find("VictoryPanel");
        ChapterCard card = Object.FindAnyObjectByType<ChapterManager>()?.Card;
        Assert.IsNotNull(victory, "Canvas thiếu VictoryPanel" + SetupHint);
        Assert.IsNotNull(card, "Chưa có ChapterCard" + SetupHint);

        Waves.AttachedVictory.Show("THEY MADE IT!", "The evacuation ship is safe");
        yield return new WaitForSecondsRealtime(1.5f);

        foreach (TMP_Text text in victory.GetComponentsInChildren<TMP_Text>(false).Concat(card.GetComponentsInChildren<TMP_Text>(true)))
        {
            text.ForceMeshUpdate();
            Rect box = text.rectTransform.rect;
            Assert.LessOrEqual(text.preferredHeight, box.height + 0.5f, text.name + " cao hơn ô chứa" + SetupHint);
            Assert.LessOrEqual(text.preferredWidth, box.width + 0.5f, text.name + " (" + text.text + ") rộng hơn ô chứa" + SetupHint);

            foreach (char c in text.text)
                Assert.IsTrue(text.font.HasCharacter(c, true, true), text.name + " thiếu ký tự '" + c + "'");
        }

        Waves.AttachedVictory.KeepPlaying();
    }
}
