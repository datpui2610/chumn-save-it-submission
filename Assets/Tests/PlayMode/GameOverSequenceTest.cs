using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GameOverSequenceTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Style Pause + Game Over rồi thử lại";
    private const float AfterSequence = 1.3f;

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

    private static IEnumerator LoadGame(int bestWave)
    {
        PlayerPrefs.SetInt(BestWaveKey, bestWave);
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    private static Transform Panel => Object.FindFirstObjectByType<GameManager>().gameOverPanel.transform;

    private static RectTransform Find(string path)
    {
        Transform t = Panel.Find(path);
        Assert.IsNotNull(t, "GameOverPanel thiếu " + path + SetupHint);
        return (RectTransform)t;
    }

    private static string Text(string path)
    {
        return Find(path).GetComponentInChildren<TMP_Text>(true).text;
    }

    private static string EnglishOf(string path)
    {
        LocalizedText localized = Find(path).GetComponentInChildren<LocalizedText>(true);
        Assert.IsNotNull(localized, path + ": chưa gắn mã dịch — chạy Tools > Chumn Language > Apply Text Keys");
        return Loc.Resolve(Loc.Table, localized.Key, GameLanguage.English);
    }

    private static void TriggerGameOver()
    {
        Object.FindFirstObjectByType<GameManager>().GameOver();
    }

    private static void ReachWave(int waveNumber)
    {
        WaveManager wave = Object.FindFirstObjectByType<WaveManager>();
        typeof(WaveManager).GetProperty(nameof(WaveManager.CurrentWave)).SetValue(wave, waveNumber);
        HighScore.ReportWave(waveNumber);
    }

    private static Rect RectIn(RectTransform root, RectTransform child)
    {
        var corners = new Vector3[4];
        child.GetWorldCorners(corners);
        Vector2 min = root.InverseTransformPoint(corners[0]);
        Vector2 max = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    [UnityTest]
    public IEnumerator GameOver_ClosesShopAndPause()
    {
        yield return LoadGame(0);
        ShopManager shop = Object.FindFirstObjectByType<ShopManager>();
        PauseManager pause = Object.FindFirstObjectByType<PauseManager>();

        shop.OpenShop();
        yield return null;
        TriggerGameOver();
        yield return new WaitForSecondsRealtime(0.3f);

        Assert.IsFalse(shop.IsShopOpen, "Game Over phải đóng Shop");
        Assert.IsFalse(shop.shopPanel.activeSelf, "Bảng Shop phải tắt sau khi mờ");
        Assert.IsTrue(Panel.gameObject.activeSelf, "Bảng Game Over phải hiện");
        Assert.AreEqual(0f, Time.timeScale, "Game Over vẫn dừng game");
        Assert.IsFalse(pause.IsPaused);
    }

    [UnityTest]
    public IEnumerator GameOver_WhilePaused_ClosesPause()
    {
        yield return LoadGame(0);
        PauseManager pause = Object.FindFirstObjectByType<PauseManager>();

        pause.Pause();
        yield return null;
        Assert.IsTrue(pause.IsPaused);
        TriggerGameOver();
        yield return new WaitForSecondsRealtime(0.3f);

        Assert.IsFalse(pause.IsPaused, "Game Over phải đóng Pause");
        Assert.AreEqual(0f, Time.timeScale, "Game Over vẫn dừng game");
        Assert.IsTrue(Panel.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator Buttons_LockedAtFirst_ThenClickable_WhileTimeStopped()
    {
        yield return LoadGame(0);

        TriggerGameOver();
        CanvasGroup buttons = Find("Buttons").GetComponent<CanvasGroup>();
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsFalse(buttons.interactable, "Nút phải khóa ngay khi Game Over");
        Assert.IsFalse(buttons.blocksRaycasts);
        Assert.AreEqual(0f, buttons.alpha);

        yield return new WaitForSecondsRealtime(0.8f);
        Assert.IsFalse(buttons.interactable, "Chưa tới 1s");

        yield return new WaitForSecondsRealtime(0.45f);
        Assert.IsTrue(buttons.interactable, "Quá 1s phải bấm được");
        Assert.IsTrue(buttons.blocksRaycasts);
        Assert.AreEqual(1f, buttons.alpha, 0.001f);
    }

    [UnityTest]
    public IEnumerator Sequence_EndsWithWaveBestTitleAndBackdrop()
    {
        yield return LoadGame(0);

        RectTransform title = Find("GameOverText");
        Vector2 home = title.anchoredPosition;

        TriggerGameOver();
        Assert.IsFalse(title.gameObject.activeSelf, "Chữ GAME OVER chỉ rơi xuống sau khi nền tối dần");

        yield return new WaitForSecondsRealtime(AfterSequence);

        Assert.AreEqual(Loc.Get("gameover.title"), title.GetComponent<TMP_Text>().text);
        Assert.IsTrue(title.gameObject.activeSelf);
        Assert.AreEqual(home.y, title.anchoredPosition.y, 0.01f, "Chữ phải về đúng vị trí gốc");
        Assert.AreEqual(GameOverSequence.BackdropAlpha, Find("GameOverBackdrop").GetComponent<CanvasGroup>().alpha, 0.001f);
        Assert.AreEqual(1f, Find("StatsCard").GetComponent<CanvasGroup>().alpha, 0.001f);
        Assert.AreEqual(Loc.Get("stats.wave"), Text("StatsCard/WaveLabel"));
        Assert.AreEqual("1", Text("StatsCard/WaveNumber"));
        Assert.AreEqual(Loc.Format("stats.best", 1), Text("StatsCard/BestText"));
    }

    [UnityTest]
    public IEnumerator FirstRun_NoRecordBadge()
    {
        yield return LoadGame(0);

        TriggerGameOver();
        yield return new WaitForSecondsRealtime(AfterSequence);

        Assert.IsFalse(Find("RecordBadge").gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator BeatingBest_ShowsRecordBadge_AfterCountUp()
    {
        yield return LoadGame(1);
        ReachWave(2);

        TriggerGameOver();
        Assert.IsFalse(Find("RecordBadge").gameObject.activeSelf, "Huy hiệu hiện sau khi số đếm xong");

        yield return new WaitForSecondsRealtime(AfterSequence);

        Assert.IsTrue(Find("RecordBadge").gameObject.activeSelf);
        Assert.AreEqual(Loc.Get("stats.newrecord"), Text("RecordBadge"));
        Assert.AreEqual("2", Text("StatsCard/WaveNumber"));
        Assert.AreEqual(Loc.Format("stats.best", 2), Text("StatsCard/BestText"));
    }

    [UnityTest]
    public IEnumerator RecordBadge_FrameKeepsKitColor_LabelIsGold()
    {
        yield return LoadGame(0);

        Assert.AreEqual(Color.white, Find("RecordBadge").GetComponent<Image>().color, "Viền huy hiệu bị tô màu" + SetupHint);
        Assert.AreEqual(UiPalette.Gold, Find("RecordBadge/RecordLabel").GetComponent<TMP_Text>().color);
    }

    [UnityTest]
    public IEnumerator Buttons_WiredWithFeedback_AndKitSprites()
    {
        yield return LoadGame(0);

        Assert.AreEqual("RESTART", EnglishOf("Buttons/RestartButton"));
        Assert.AreEqual("MAIN MENU", EnglishOf("Buttons/QuitButton"));

        Button restart = Find("Buttons/RestartButton").GetComponent<Button>();
        Button quit = Find("Buttons/QuitButton").GetComponent<Button>();
        Assert.AreEqual("RestartGame", restart.onClick.GetPersistentMethodName(0));
        Assert.AreEqual("QuitToMainMenu", quit.onClick.GetPersistentMethodName(0));
        Assert.IsNotNull(restart.GetComponent<UiButtonFeedback>(), "RESTART thiếu phản hồi" + SetupHint);
        Assert.IsNotNull(quit.GetComponent<UiButtonFeedback>(), "MAIN MENU thiếu phản hồi" + SetupHint);

        Assert.IsFalse(Panel.GetComponent<Image>().enabled, "Nền trắng cũ của GameOverPanel phải tắt" + SetupHint);
        Assert.IsNull(Panel.GetComponentInChildren<GameOverStatsUI>(true), "Dòng WAVE | BEST cũ phải bị xóa" + SetupHint);

        RectTransform backdrop = Find("GameOverBackdrop");
        Assert.AreEqual(Vector2.zero, backdrop.anchorMin, "Lớp tối phải phủ kín mọi tỉ lệ màn");
        Assert.AreEqual(Vector2.one, backdrop.anchorMax, "Lớp tối phải phủ kín mọi tỉ lệ màn");

        if (!File.Exists("Assets/Art/UI/Kit/card.png"))
            Assert.Ignore("Chưa có UI kit (bỏ qua kiểm tra mảnh kit)");

        Assert.AreEqual("card", Find("StatsCard").GetComponent<Image>().sprite.name);
        Assert.AreEqual("btn_cyan", restart.GetComponent<Image>().sprite.name);
        Assert.AreEqual("btn_dark", quit.GetComponent<Image>().sprite.name);
    }

    [UnityTest]
    public IEnumerator Texts_FitBoxes_UseUiFont_AndHaveAllGlyphs()
    {
        yield return LoadGame(1);
        ReachWave(99);

        TriggerGameOver();
        yield return new WaitForSecondsRealtime(AfterSequence);

        foreach (TMP_Text text in Panel.GetComponentsInChildren<TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            Rect box = text.rectTransform.rect;
            Assert.LessOrEqual(text.preferredHeight, box.height + 0.5f, text.name + " cao hơn ô chứa" + SetupHint);
            Assert.LessOrEqual(text.preferredWidth, box.width + 0.5f, text.name + " rộng hơn ô chứa" + SetupHint);
            Assert.IsFalse(text.isTextTruncated, text.name + " đang bị cắt chữ" + SetupHint);

            foreach (char c in text.text)
                Assert.IsTrue(text.font.HasCharacter(c, true, true), text.name + " thiếu ký tự '" + c + "'");

            if (File.Exists("Assets/Fonts/ChakraPetch-Bold SDF.asset"))
                StringAssert.StartsWith("ChakraPetch", text.font.name, text.name + " chưa dùng font Chakra Petch" + SetupHint);
        }
    }

    [UnityTest]
    public IEnumerator Layout_InsideScreen_WithoutOverlap()
    {
        yield return LoadGame(1);
        ReachWave(2);

        TriggerGameOver();
        yield return new WaitForSecondsRealtime(AfterSequence);

        RectTransform panel = (RectTransform)Panel;
        string[] rows = { "GameOverText", "StatsCard", "RecordBadge", "Buttons/RestartButton" };

        for (int i = 0; i < rows.Length; i++)
        {
            Rect r = RectIn(panel, Find(rows[i]));
            Assert.LessOrEqual(Mathf.Abs(r.center.x) + r.width / 2f, 1728f / 2f, rows[i] + " tràn ngang");
            Assert.LessOrEqual(r.yMax, 540f, rows[i] + " tràn trên");
            Assert.GreaterOrEqual(r.yMin, -540f, rows[i] + " tràn dưới");

            if (i > 0)
                Assert.LessOrEqual(r.yMax, RectIn(panel, Find(rows[i - 1])).yMin, rows[i] + " chồng lên " + rows[i - 1] + SetupHint);
        }

        Assert.LessOrEqual(RectIn(panel, Find("Buttons/RestartButton")).xMax, RectIn(panel, Find("Buttons/QuitButton")).xMin, "2 nút chồng nhau" + SetupHint);
    }
}
