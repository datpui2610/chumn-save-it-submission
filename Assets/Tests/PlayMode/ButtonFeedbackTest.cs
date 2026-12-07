using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ButtonFeedbackTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Style Menu + Intro Buttons rồi thử lại";
    private const float SettleSeconds = 0.25f;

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

    private static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        yield return null;
        yield return null;
    }

    private static Button[] AllButtons()
    {
        return Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    private static Button FindButton(string name)
    {
        Button button = System.Array.Find(AllButtons(), b => b.name == name);
        Assert.IsNotNull(button, "Scene thiếu nút " + name);
        return button;
    }

    private static void AssertEveryButtonHasFeedbackAndOneClick(string scene)
    {
        Button[] buttons = AllButtons();
        Assert.IsNotEmpty(buttons, scene + " không có nút nào");

        foreach (Button button in buttons)
        {
            UiButtonFeedback feedback = button.GetComponent<UiButtonFeedback>();
            Assert.IsNotNull(feedback, scene + "/" + button.name + " chưa có cảm giác nhấn" + SetupHint);

            bool audioManagerClicks = button.GetComponent<EventTrigger>() != null;
            Assert.AreNotEqual(audioManagerClicks, feedback.PlaysClick, scene + "/" + button.name + " phải có đúng 1 tiếng click" + SetupHint);
        }
    }

    private static float Brightness(Button button)
    {
        Graphic graphic = button.targetGraphic;
        Color c = graphic.color * graphic.canvasRenderer.GetColor();
        return c.r + c.g + c.b;
    }

    private static IEnumerator AssertPressFeel(Button button, float idleTolerance = 0.01f)
    {
        GameObject go = button.gameObject;
        var data = new PointerEventData(EventSystem.current);

        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerEnterHandler);
        yield return new WaitForSecondsRealtime(SettleSeconds);
        Assert.AreEqual(UiButtonFeedback.HoverScale, go.transform.localScale.x, 0.01f, go.name + " không phóng to khi di chuột" + SetupHint);
        float hoverBrightness = Brightness(button);

        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSecondsRealtime(SettleSeconds);
        Assert.AreEqual(UiButtonFeedback.PressedScale, go.transform.localScale.x, 0.01f, go.name + " không thu nhỏ khi nhấn" + SetupHint);
        Assert.Less(Brightness(button), hoverBrightness * 0.85f, go.name + " không tối đi khi nhấn");

        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerExitHandler);
        yield return new WaitForSecondsRealtime(SettleSeconds);
        Assert.AreEqual(1f, go.transform.localScale.x, idleTolerance, go.name + " không trở về cỡ gốc");
    }

    private static void AssertCloseButtonVisible(Button button)
    {
        foreach (CanvasGroup group in button.GetComponentsInParent<CanvasGroup>())
            Assert.Greater(group.alpha, 0f, button.name + " đang trong suốt, nhấn không thấy gì" + SetupHint);

        Image image = button.GetComponent<Image>();
        Assert.IsNotNull(image.sprite, button.name + " chưa có hình" + SetupHint);
        StringAssert.Contains("btn_close", image.sprite.name, button.name + " chưa dùng mảnh kit" + SetupHint);

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>())
            Assert.Fail(button.name + " còn hiện chữ cũ \"" + label.text + "\"" + SetupHint);
    }

    [UnityTest]
    public IEnumerator GameScene_EveryButtonHasFeedback_OneClick()
    {
        yield return Load("Game");
        AssertEveryButtonHasFeedbackAndOneClick("Game");
    }

    [UnityTest]
    public IEnumerator MainMenu_EveryButtonHasFeedback_OneClick()
    {
        yield return Load("MainMenu");
        AssertEveryButtonHasFeedbackAndOneClick("MainMenu");
    }

    [UnityTest]
    public IEnumerator Intro_EveryButtonHasFeedback_OneClick()
    {
        yield return Load("Intro");
        AssertEveryButtonHasFeedbackAndOneClick("Intro");
    }

    [UnityTest]
    public IEnumerator MainMenu_Buttons_HoverGrow_PressShrink_ThenRecover()
    {
        yield return Load("MainMenu");

        foreach (string name in new[] { "HowToPlayButton", "SettingsButton", "QuitButton" })
            yield return AssertPressFeel(FindButton(name));

        yield return AssertPressFeel(FindButton("PlayButton"), 0.035f);
    }

    [UnityTest]
    public IEnumerator PlayButton_Breathes_WhenIdle()
    {
        yield return Load("MainMenu");
        Transform play = FindButton("PlayButton").transform;

        float largest = 0f;
        for (float t = 0f; t < 1.7f; t += Time.unscaledDeltaTime)
        {
            largest = Mathf.Max(largest, play.localScale.x);
            yield return null;
        }

        Assert.Greater(largest, 1.015f, "Nút PLAY phải thở" + SetupHint);
        Assert.LessOrEqual(largest, 1.035f, "Thở quá mạnh");
    }

    [UnityTest]
    public IEnumerator Shop_Buttons_PressFeel_WhileTimeStopped()
    {
        yield return Load("Game");
        CoinManager.Instance.SetCoins(99999);
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        yield return new WaitForSecondsRealtime(0.4f);

        yield return AssertPressFeel(FindButton("UpgradesTabButton"));
        yield return AssertPressFeel(FindButton("AbilitiesTabButton"));
        yield return AssertPressFeel(FindButton("BonusTabButton"));
        yield return AssertPressFeel(FindButton("ContinueButton"));

        Button price = System.Array.Find(AllButtons(), b => b.name == "UPGRADE" && b.gameObject.activeInHierarchy && b.IsInteractable());
        Assert.IsNotNull(price, "Shop không có nút giá nào mua được");
        yield return AssertPressFeel(price);
    }

    [UnityTest]
    public IEnumerator Pause_Buttons_PressFeel_WhileTimeStopped()
    {
        yield return Load("Game");
        Object.FindFirstObjectByType<PauseManager>().Pause();
        yield return new WaitForSecondsRealtime(0.4f);

        yield return AssertPressFeel(FindButton("ResumeButton"));
    }

    [UnityTest]
    public IEnumerator HowToPlay_CloseButton_VisiblePressFeel_StillCloses()
    {
        yield return Load("MainMenu");
        MainMenuManager menu = Object.FindFirstObjectByType<MainMenuManager>();
        Button back = FindButton("BackButton");

        menu.OpenHowToPlay();
        yield return null;

        AssertCloseButtonVisible(back);
        yield return AssertPressFeel(back);

        ExecuteEvents.Execute(back.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.IsFalse(menu.howToPlayPanel.activeSelf, "Bấm X phải đóng How To Play");
    }

    [UnityTest]
    public IEnumerator Settings_CloseButton_VisiblePressFeel_StillCloses()
    {
        yield return Load("MainMenu");
        MainMenuManager menu = Object.FindFirstObjectByType<MainMenuManager>();
        Button back = FindButton("CloseButton");

        menu.OpenSettings();
        yield return null;

        AssertCloseButtonVisible(back);
        yield return AssertPressFeel(back);

        ExecuteEvents.Execute(back.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.IsFalse(menu.settingsPanel.activeSelf, "Bấm X phải đóng Settings");
    }

    [UnityTest]
    public IEnumerator Intro_NextButton_HoverGrow_PressShrink_ThenRecover()
    {
        yield return Load("Intro");
        yield return AssertPressFeel(FindButton("NextButton"));
    }

    [UnityTest]
    public IEnumerator Intro_LockedPrevButton_DoesNotShrink()
    {
        yield return Load("Intro");
        Button prev = FindButton("PrevButton");
        Assert.IsFalse(prev.IsInteractable(), "Khung đầu nút Trước phải khóa");

        var data = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(prev.gameObject, data, ExecuteEvents.pointerEnterHandler);
        ExecuteEvents.Execute(prev.gameObject, data, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSecondsRealtime(SettleSeconds);

        Assert.AreEqual(1f, prev.transform.localScale.x, 0.01f);
    }
}
