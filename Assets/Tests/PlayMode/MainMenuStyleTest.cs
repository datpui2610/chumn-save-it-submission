using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MainMenuStyleTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Style Menu + Intro Buttons rồi thử lại";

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
    }

    private static IEnumerator LoadMenu()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
    }

    private static MainMenuManager Menu => Object.FindFirstObjectByType<MainMenuManager>();

    private static Transform Canvas => Menu.howToPlayPanel.transform.parent;

    [UnityTest]
    public IEnumerator BestWave_DrawnUnderPanels()
    {
        yield return LoadMenu();

        Transform best = Object.FindFirstObjectByType<BestWaveText>(FindObjectsInactive.Include).transform;

        Assert.AreEqual(Canvas, best.parent, "BEST WAVE và bảng phải cùng Canvas");
        Assert.Less(best.GetSiblingIndex(), Menu.howToPlayPanel.transform.GetSiblingIndex(), "BEST WAVE đè lên How To Play" + SetupHint);
        Assert.Less(best.GetSiblingIndex(), Menu.settingsPanel.transform.GetSiblingIndex(), "BEST WAVE đè lên Settings" + SetupHint);
    }

    [UnityTest]
    public IEnumerator BestWave_PillHidden_WithoutRecord()
    {
        PlayerPrefs.DeleteKey(BestWaveKey);
        yield return LoadMenu();

        Transform pill = Canvas.Find("BestWavePill");
        Assert.IsNotNull(pill, "Thiếu viên nền BEST WAVE" + SetupHint);
        Assert.IsFalse(pill.gameObject.activeSelf, "Chưa chơi lần nào phải ẩn viên nền");
    }

    [UnityTest]
    public IEnumerator BestWave_ShowsRecord_OnPill()
    {
        PlayerPrefs.SetInt(BestWaveKey, 12);
        yield return LoadMenu();

        Assert.IsTrue(Canvas.Find("BestWavePill").gameObject.activeSelf);
        Assert.Less(Canvas.Find("BestWavePill").GetSiblingIndex(), Object.FindFirstObjectByType<BestWaveText>().transform.GetSiblingIndex(), "Viên nền phải nằm sau chữ" + SetupHint);
        Assert.AreEqual(Loc.Format("menu.bestwave", 12), Object.FindFirstObjectByType<BestWaveText>().GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator Layout_KeepsAspect_AtAnyScreenShape()
    {
        yield return LoadMenu();

        Assert.AreEqual(1f, Canvas.GetComponent<CanvasScaler>().matchWidthOrHeight, 0.001f, "Canvas phải Match = 1" + SetupHint);

        AspectRatioFitter background = Canvas.Find("Background").GetComponent<AspectRatioFitter>();
        Assert.IsNotNull(background, "Ảnh nền đang bị kéo giãn" + SetupHint);
        Assert.AreEqual(AspectRatioFitter.AspectMode.EnvelopeParent, background.aspectMode);
    }

    [UnityTest]
    public IEnumerator OneSetOfVolumeSliders()
    {
        yield return LoadMenu();

        foreach (string name in new[] { "MasterVolumeSlider", "SFXVolumeSlider", "BGMVolumeSlider" })
        {
            int count = 0;
            foreach (Slider slider in Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (slider.name == name)
                    count++;
            }

            Assert.AreEqual(1, count, name + " phải có đúng 1 cái (bảng Settings cũ đã xóa)" + SetupHint);
        }

        Assert.IsNotNull(Menu.settingsPanel.GetComponent<SettingsMenu>(), "MainMenu phải dùng bảng Settings chung" + SetupHint);
    }

    [UnityTest]
    public IEnumerator HandleEscape_ClosesSettings_ThenHowToPlay()
    {
        yield return LoadMenu();

        Menu.OpenHowToPlay();
        Menu.OpenSettings();
        yield return null;

        Menu.HandleEscape();
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.IsFalse(Menu.settingsPanel.activeSelf, "Esc lần 1 phải đóng Settings");
        Assert.IsTrue(Menu.howToPlayPanel.activeSelf, "Esc lần 1 chưa được đóng How To Play");

        Menu.HandleEscape();
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.IsFalse(Menu.howToPlayPanel.activeSelf, "Esc lần 2 phải đóng How To Play");
    }

    [UnityTest]
    public IEnumerator Texts_FitBoxes()
    {
        PlayerPrefs.SetInt(BestWaveKey, 999);
        yield return LoadMenu();

        Menu.OpenSettings();
        yield return new WaitForSecondsRealtime(0.4f);

        foreach (TMP_Text text in Canvas.GetComponentsInChildren<TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            Rect box = text.rectTransform.rect;
            Assert.LessOrEqual(text.preferredHeight, box.height + 0.5f, text.name + " cao hơn ô chứa" + SetupHint);
            Assert.LessOrEqual(text.preferredWidth, box.width + 0.5f, text.name + " rộng hơn ô chứa" + SetupHint);
        }
    }

    private static readonly string[] HowToPlayKeys =
    {
        "htp.title", "htp.move", "htp.jump", "htp.slash", "htp.shoot", "htp.skills", "htp.pause", "htp.leftclick", "htp.rightclick", "htp.goal"
    };

    [UnityTest]
    public IEnumerator HowToPlay_OnePage_SixRows_LocalizedAndFit([Values(GameLanguage.Vietnamese, GameLanguage.English)] GameLanguage language)
    {
        const string Hint = " — chạy Tools > Chumn UI > Rebuild How To Play";
        Loc.SetLanguage(language);
        try
        {
            yield return LoadMenu();
            Menu.OpenHowToPlay();
            yield return new WaitForSecondsRealtime(0.3f);

            Transform frame = Menu.howToPlayPanel.transform.Find("HowToPlayFrame");
            Assert.IsNotNull(frame, "Thiếu khung hướng dẫn 1 trang" + Hint);
            Assert.AreEqual(1, Menu.howToPlayPanel.GetComponentsInChildren<Button>(true).Length, "Chỉ còn nút X, không có nút chuyển trang" + Hint);

            LocalizedText[] labels = frame.GetComponentsInChildren<LocalizedText>(false);
            CollectionAssert.AreEquivalent(HowToPlayKeys, System.Array.ConvertAll(labels, l => l.Key), "Chữ trên bảng" + Hint);
            foreach (LocalizedText label in labels)
                Assert.AreEqual(Loc.Get(label.Key), label.GetComponent<TMP_Text>().text, label.Key + ": chữ theo ngôn ngữ");

            int rows = 0;
            foreach (Transform child in frame)
            {
                if (!child.name.StartsWith("Row_"))
                    continue;
                rows++;
                Assert.IsNotNull(child.Find("Key"), child.name + ": thiếu ô phím" + Hint);
            }
            Assert.AreEqual(6, rows, "6 dòng điều khiển" + Hint);

            foreach (TMP_Text text in frame.GetComponentsInChildren<TMP_Text>(false))
            {
                text.ForceMeshUpdate();
                Rect box = text.rectTransform.rect;
                Assert.LessOrEqual(text.textBounds.size.x, box.width, text.text + ": rộng hơn ô (" + language + ")" + Hint);
                Assert.LessOrEqual(text.textBounds.size.y, box.height, text.text + ": cao hơn ô (" + language + ")" + Hint);
            }
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }
}
