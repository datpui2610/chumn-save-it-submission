using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PauseMenuTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Style Pause + Game Over rồi thử lại";
    private const float FrameThickness = 37f;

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

    private static PauseManager Manager => Object.FindFirstObjectByType<PauseManager>();

    private static Transform Canvas => Object.FindFirstObjectByType<PlanetHealthUI>().transform;

    private static Transform PausePanel
    {
        get
        {
            Transform panel = Canvas.Find("PausePanel");
            Assert.IsNotNull(panel, "Canvas thiếu PausePanel");
            return panel;
        }
    }

    private static RectTransform Find(string path)
    {
        Transform t = PausePanel.Find(path);
        Assert.IsNotNull(t, "PausePanel thiếu " + path + SetupHint);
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

    private static void Click(GameObject go)
    {
        ExecuteEvents.Execute(go, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
    }

    private static Rect RectIn(RectTransform root, RectTransform child)
    {
        var corners = new Vector3[4];
        child.GetWorldCorners(corners);
        Vector2 min = root.InverseTransformPoint(corners[0]);
        Vector2 max = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void AssertInsideFrame(RectTransform panel, RectTransform child)
    {
        Rect frame = panel.rect;
        Rect r = RectIn(panel, child);
        Assert.GreaterOrEqual(r.xMin, frame.xMin + FrameThickness, child.name + " tràn viền trái" + SetupHint);
        Assert.LessOrEqual(r.xMax, frame.xMax - FrameThickness, child.name + " tràn viền phải" + SetupHint);
        Assert.GreaterOrEqual(r.yMin, frame.yMin + FrameThickness, child.name + " tràn viền dưới" + SetupHint);
        Assert.LessOrEqual(r.yMax, frame.yMax - FrameThickness, child.name + " tràn viền trên" + SetupHint);
    }

    [UnityTest]
    public IEnumerator PauseButton_OpensPause_WithStats()
    {
        yield return LoadGame();
        CoinManager.Instance.SetCoins(1250);

        Click(Canvas.Find("PauseButton").gameObject);
        yield return null;

        Assert.IsTrue(Manager.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(PausePanel.gameObject.activeSelf);
        Assert.AreEqual(PauseManager.FormatWave(1), Text("Panel/PauseStats/WaveLabel"));
        Assert.AreEqual("1,250", Text("Panel/PauseStats/CoinLabel"));
    }

    [UnityTest]
    public IEnumerator Stats_LongValues_StayInsideFrame()
    {
        yield return LoadGame();
        CoinManager.Instance.SetCoins(1250000);

        Manager.Pause();
        yield return new WaitForSecondsRealtime(0.4f);

        RectTransform panel = Find("Panel");
        foreach (string item in new[] { "WaveLabel", "CoinIcon", "CoinLabel" })
            AssertInsideFrame(panel, Find("Panel/PauseStats/" + item));
    }

    [UnityTest]
    public IEnumerator Esc_Toggles_AndReopensWhileClosing()
    {
        yield return LoadGame();

        Manager.HandleEscape();
        Assert.IsTrue(Manager.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
        yield return null;

        Manager.HandleEscape();
        Assert.IsFalse(Manager.IsPaused, "Cờ logic phải đổi ngay");
        Assert.AreEqual(1f, Time.timeScale);
        yield return null;

        Manager.HandleEscape();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsTrue(Manager.IsPaused);
        Assert.IsTrue(PausePanel.gameObject.activeSelf, "Bảng không được tự tắt muộn khi đã mở lại");

        Manager.HandleEscape();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(PausePanel.gameObject.activeSelf, "Đóng xong phải tắt bảng");
    }

    [UnityTest]
    public IEnumerator Esc_IgnoredWhenShopOpen()
    {
        yield return LoadGame();

        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Manager.HandleEscape();

        Assert.IsFalse(Manager.IsPaused);
    }

    [UnityTest]
    public IEnumerator Esc_IgnoredAfterGameOver()
    {
        yield return LoadGame();

        Object.FindFirstObjectByType<GameManager>().GameOver();
        Manager.HandleEscape();

        Assert.IsFalse(Manager.IsPaused);
        Assert.IsFalse(PausePanel.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator ResumeButton_Click_ResumesGame()
    {
        yield return LoadGame();
        Manager.Pause();
        yield return null;

        Click(Find("Panel/ResumeButton").gameObject);

        Assert.IsFalse(Manager.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Panel_UsesKit_ButtonsWiredWithFeedback()
    {
        yield return LoadGame();

        Assert.AreEqual("PAUSED", EnglishOf("Panel/PauseText"));
        Assert.AreEqual("RESUME", EnglishOf("Panel/ResumeButton"));
        Assert.AreEqual("SETTINGS", EnglishOf("Panel/SettingsButton"));
        Assert.AreEqual("MAIN MENU", EnglishOf("Panel/QuitButton"));

        Button resume = Find("Panel/ResumeButton").GetComponent<Button>();
        Button settings = Find("Panel/SettingsButton").GetComponent<Button>();
        Button quit = Find("Panel/QuitButton").GetComponent<Button>();
        Assert.AreEqual("Resume", resume.onClick.GetPersistentMethodName(0));
        Assert.AreEqual("OpenSettings", settings.onClick.GetPersistentMethodName(0));
        Assert.AreEqual("QuitToMainMenu", quit.onClick.GetPersistentMethodName(0));
        Assert.IsNotNull(resume.GetComponent<UiButtonFeedback>(), "RESUME thiếu phản hồi" + SetupHint);
        Assert.IsNotNull(quit.GetComponent<UiButtonFeedback>(), "MAIN MENU thiếu phản hồi" + SetupHint);

        Assert.IsFalse(PausePanel.GetComponent<Image>().enabled, "Nền trắng cũ của PausePanel phải tắt" + SetupHint);
        Assert.IsNotNull(PausePanel.GetComponent<UiPanelTransition>(), "Thiếu hoạt ảnh mở / đóng" + SetupHint);

        RectTransform backdrop = Find("PauseBackdrop");
        Assert.AreEqual(Vector2.zero, backdrop.anchorMin, "Lớp tối phải phủ kín mọi tỉ lệ màn");
        Assert.AreEqual(Vector2.one, backdrop.anchorMax, "Lớp tối phải phủ kín mọi tỉ lệ màn");

        if (!File.Exists("Assets/Art/UI/Kit/panel.png"))
            Assert.Ignore("Chưa có UI kit (bỏ qua kiểm tra mảnh kit)");

        Assert.AreEqual("panel_clean", Find("Panel").GetComponent<Image>().sprite.name, "Khung chỉ còn viền xanh (2026-11-29)");
        Assert.AreEqual("btn_cyan", resume.GetComponent<Image>().sprite.name);
        Assert.AreEqual("btn_dark", settings.GetComponent<Image>().sprite.name);
        Assert.AreEqual("btn_dark", quit.GetComponent<Image>().sprite.name);
    }

    [UnityTest]
    public IEnumerator Texts_FitBoxes_UseUiFont_AndHaveAllGlyphs()
    {
        yield return LoadGame();
        Manager.Pause();
        yield return new WaitForSecondsRealtime(0.4f);

        foreach (TMP_Text text in PausePanel.GetComponentsInChildren<TMP_Text>(false))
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
    public IEnumerator Content_StaysInsideFrame_WithoutOverlap()
    {
        yield return LoadGame();
        Manager.Pause();
        yield return new WaitForSecondsRealtime(0.4f);

        RectTransform panel = Find("Panel");
        string[] rows = { "PauseText", "PauseStats", "ResumeButton", "SettingsButton", "QuitButton" };

        for (int i = 0; i < rows.Length; i++)
        {
            AssertInsideFrame(panel, Find("Panel/" + rows[i]));

            if (i > 0)
            {
                float upperBottom = RectIn(panel, Find("Panel/" + rows[i - 1])).yMin;
                float lowerTop = RectIn(panel, Find("Panel/" + rows[i])).yMax;
                Assert.LessOrEqual(lowerTop, upperBottom, rows[i] + " chồng lên " + rows[i - 1] + SetupHint);
            }
        }
    }
}
