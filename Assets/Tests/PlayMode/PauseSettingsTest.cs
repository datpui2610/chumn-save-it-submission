using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PauseSettingsTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";

    private bool hadBestWave;
    private int savedBestWave;
    private bool hadShake;
    private int savedShake;
    private static readonly string[] VolumeKeys = { "MasterVolume", "SFXVolume", "BGMVolume" };
    private readonly bool[] hadVolume = new bool[VolumeKeys.Length];
    private readonly float[] savedVolume = new float[VolumeKeys.Length];

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        hadShake = PlayerPrefs.HasKey(GameSettings.CameraShakeKey);
        savedShake = PlayerPrefs.GetInt(GameSettings.CameraShakeKey, 1);

        for (int i = 0; i < VolumeKeys.Length; i++)
        {
            hadVolume[i] = PlayerPrefs.HasKey(VolumeKeys[i]);
            savedVolume[i] = PlayerPrefs.GetFloat(VolumeKeys[i], 1f);
        }
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave) PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else PlayerPrefs.DeleteKey(BestWaveKey);

        if (hadShake) PlayerPrefs.SetInt(GameSettings.CameraShakeKey, savedShake);
        else PlayerPrefs.DeleteKey(GameSettings.CameraShakeKey);

        for (int i = 0; i < VolumeKeys.Length; i++)
        {
            if (hadVolume[i]) PlayerPrefs.SetFloat(VolumeKeys[i], savedVolume[i]);
            else PlayerPrefs.DeleteKey(VolumeKeys[i]);
        }

        PlayerPrefs.Save();
        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
        {
            Object.Destroy(AudioManager.Instance.gameObject);
            AudioManager.Instance = null;
        }
    }

    private static IEnumerator LoadGameFromMenu()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    private static PauseManager Manager => Object.FindFirstObjectByType<PauseManager>();

    private static SettingsMenu Settings
    {
        get
        {
            SettingsMenu menu = Object.FindFirstObjectByType<SettingsMenu>(FindObjectsInactive.Include);
            Assert.IsNotNull(menu, "Scene Game thiếu bảng Settings" + SetupHint);
            return menu;
        }
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
                return t;
        }

        Assert.Fail(root.name + " thiếu " + name + SetupHint);
        return null;
    }

    private static void Click(Transform target)
    {
        ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
    }

    [UnityTest]
    public IEnumerator SettingsButton_OpensSettings_FromPause()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        yield return null;

        Click(FindDeep(Object.FindFirstObjectByType<PlanetHealthUI>().transform.Find("PausePanel"), "SettingsButton"));
        yield return null;

        Assert.IsTrue(Settings.IsOpen);
        Assert.IsTrue(Manager.IsPaused, "Mở Settings vẫn phải đang Pause");
    }

    [UnityTest]
    public IEnumerator Esc_ClosesSettingsFirst_ThenResumes()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;
        Assert.IsTrue(Settings.IsOpen);

        Manager.HandleEscape();
        Assert.IsFalse(Settings.IsOpen, "Esc lần 1 phải đóng Settings");
        Assert.IsTrue(Manager.IsPaused, "Esc lần 1 chưa được chơi tiếp");
        Assert.AreEqual(0f, Time.timeScale);

        Manager.HandleEscape();
        Assert.IsFalse(Manager.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator CloseButton_ClosesSettings_KeepsPause()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        Click(FindDeep(Settings.transform, "CloseButton"));
        yield return new WaitForSecondsRealtime(0.25f);

        Assert.IsFalse(Settings.gameObject.activeSelf);
        Assert.IsTrue(Manager.IsPaused);
    }

    [UnityTest]
    public IEnumerator Resume_AlsoClosesSettings()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        Manager.Resume();
        yield return new WaitForSecondsRealtime(0.25f);

        Assert.IsFalse(Settings.gameObject.activeSelf);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator VolumeSlider_InGame_ChangesMixer()
    {
        yield return LoadGameFromMenu();

        AudioManager audio = AudioManager.Instance;
        Assert.IsNotNull(audio, "Thiếu AudioManager");
        Assert.IsNotNull(audio.masterVolumeSlider, "AudioManager chưa thấy thanh trượt trong scene Game");
        Assert.AreEqual("Game", audio.masterVolumeSlider.gameObject.scene.name);

        int sliders = 0;
        foreach (Slider slider in Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (slider.name == "MasterVolumeSlider")
                sliders++;
        }

        Assert.AreEqual(1, sliders, "Chỉ được có 1 thanh Master trong scene" + SetupHint);

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        audio.masterVolumeSlider.value = 0.5f;
        yield return null;

        Assert.IsTrue(audio.audioMixer.GetFloat("MasterVolume", out float decibel));
        Assert.AreEqual(20f * Mathf.Log10(0.5f), decibel, 0.1f, "Kéo âm lượng trong game mà Mixer không đổi");
    }

    [UnityTest]
    public IEnumerator PercentLabel_FollowsSlider()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        Slider slider = FindDeep(Settings.transform, "SFXVolumeSlider").GetComponent<Slider>();
        slider.value = 0.5f;
        yield return null;

        Assert.AreEqual("50%", FindDeep(Settings.transform, "SFXValue").GetComponent<TMPro.TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator VolumeHandles_StayInsideTheirRows()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return new WaitForSecondsRealtime(0.4f);

        foreach (string name in new[] { "MasterVolumeSlider", "SFXVolumeSlider", "BGMVolumeSlider" })
        {
            Slider slider = FindDeep(Settings.transform, name).GetComponent<Slider>();
            Assert.LessOrEqual(slider.handleRect.rect.height, 50f, name + ": tay cầm cao quá, đè sang dòng khác" + SetupHint);
        }
    }

    [UnityTest]
    public IEnumerator ChoiceButtons_SelectedClearlyBrighter()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        Click(FindDeep(Settings.transform, "ShakeOffButton"));
        yield return null;
        AssertChoice("ShakeOffButton", "ShakeOnButton");

        Click(FindDeep(Settings.transform, "ShakeOnButton"));
        yield return null;
        AssertChoice("ShakeOnButton", "ShakeOffButton");
    }

    private static void AssertChoice(string selectedName, string otherName)
    {
        Transform selected = FindDeep(Settings.transform, selectedName);
        Transform other = FindDeep(Settings.transform, otherName);
        Color selectedLabel = selected.GetComponentInChildren<TMPro.TMP_Text>(true).color;
        Color otherLabel = other.GetComponentInChildren<TMPro.TMP_Text>(true).color;
        Color selectedImage = ((Image)selected.GetComponent<Button>().targetGraphic).color;
        Color otherImage = ((Image)other.GetComponent<Button>().targetGraphic).color;

        Assert.GreaterOrEqual(selectedLabel.a, 0.99f, selectedName + ": chữ nút đang chọn phải rõ");
        Assert.LessOrEqual(otherLabel.a, 0.55f, otherName + ": chữ nút không chọn phải mờ hẳn");
        Assert.Greater(selectedImage.grayscale * selectedImage.a, otherImage.grayscale * otherImage.a + 0.3f,
            "nền nút đang chọn phải sáng hơn hẳn nút còn lại");
    }

    [UnityTest]
    public IEnumerator ShakeOff_Persists_AndStopsShake()
    {
        yield return LoadGameFromMenu();
        GameSettings.CameraShakeEnabled = true;

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        Click(FindDeep(Settings.transform, "ShakeOffButton"));
        Assert.IsFalse(GameSettings.CameraShakeEnabled, "Bấm OFF phải tắt Camera Shake");

        Manager.HandleEscape();
        Manager.HandleEscape();
        yield return null;

        Transform camera = CameraShake.Instance.transform;
        Vector3 before = camera.localPosition;
        CameraShake.Instance.Shake(0.5f, 0.6f);
        yield return new WaitForSeconds(0.1f);

        Assert.AreEqual(before, camera.localPosition, "Tắt Camera Shake mà camera vẫn rung");
    }

    [UnityTest]
    public IEnumerator SelectedOption_UsesBrightButton()
    {
        yield return LoadGameFromMenu();
        GameSettings.CameraShakeEnabled = true;

        Manager.Pause();
        Manager.OpenSettings();
        yield return null;

        Image on = FindDeep(Settings.transform, "ShakeOnButton").GetComponent<Image>();
        Image off = FindDeep(Settings.transform, "ShakeOffButton").GetComponent<Image>();
        Assert.AreNotEqual(on.sprite, off.sprite, "Không phân biệt được nút đang chọn");

        Sprite selected = on.sprite;
        Click(off.transform);
        Assert.AreEqual(selected, off.sprite, "Bấm OFF phải đổi nút sáng sang OFF");
    }

    [UnityTest]
    public IEnumerator CanvasOrder_PauseAboveGameOver_SettingsLast()
    {
        yield return LoadGameFromMenu();

        Transform canvas = Object.FindFirstObjectByType<PlanetHealthUI>().transform;
        int pause = canvas.Find("PausePanel").GetSiblingIndex();
        int gameOver = canvas.Find("GameOverPanel").GetSiblingIndex();
        int shop = canvas.Find("ShopPanel").GetSiblingIndex();

        Assert.Greater(pause, gameOver);
        Assert.Greater(gameOver, shop);
        Assert.AreEqual(canvas.childCount - 1, Settings.transform.GetSiblingIndex(), "Settings phải vẽ trên cùng" + SetupHint);
    }

    [UnityTest]
    public IEnumerator Texts_FitBoxes_AllSectionsPresent()
    {
        yield return LoadGameFromMenu();

        Manager.Pause();
        Manager.OpenSettings();
        yield return new WaitForSecondsRealtime(0.4f);

        foreach (string name in new[] { "AudioHeader", "DisplayHeader", "GameplayHeader", "MasterLabel", "SFXLabel", "BGMLabel", "FullscreenLabel", "ShakeLabel", "ResolutionLabel", "ResolutionValue" })
            FindDeep(Settings.transform, name);

        foreach (TMPro.TMP_Text text in Settings.GetComponentsInChildren<TMPro.TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            Rect box = text.rectTransform.rect;
            Assert.LessOrEqual(text.preferredHeight, box.height + 0.5f, text.name + " cao hơn ô chứa" + SetupHint);
            Assert.LessOrEqual(text.preferredWidth, box.width + 0.5f, text.name + " rộng hơn ô chứa" + SetupHint);
            Assert.IsFalse(text.isTextTruncated, text.name + " đang bị cắt chữ" + SetupHint);
        }
    }

    [UnityTest]
    public IEnumerator Resolution_ArrowsCycle_AndSaveChoice()
    {
        yield return LoadGameFromMenu();
        Manager.Pause();
        Manager.OpenSettings();
        yield return new WaitForSecondsRealtime(0.3f);

        TMPro.TMP_Text value = FindDeep(Settings.transform, "ResolutionValue").GetComponent<TMPro.TMP_Text>();
        Button next = FindDeep(Settings.transform, "ResolutionNextButton").GetComponent<Button>();
        Button prev = FindDeep(Settings.transform, "ResolutionPrevButton").GetComponent<Button>();
        StringAssert.IsMatch(@"^\d+ × \d+$", value.text, "Ô độ phân giải phải ghi dạng rộng × cao" + SetupHint);

        Vector2Int[] options = DisplaySettings.GetAvailable();
        Vector2Int start = Settings.SelectedResolution;

        next.onClick.Invoke();
        Vector2Int afterNext = Settings.SelectedResolution;
        Assert.AreEqual(DisplaySettings.Format(afterNext), value.text, "Chữ đổi theo lựa chọn");
        Assert.AreEqual(afterNext, DisplaySettings.GetSaved(), "Lựa chọn được lưu");
        if (options.Length > 1)
            Assert.AreNotEqual(start, afterNext, "Có nhiều cỡ thì › phải đổi sang cỡ khác");

        prev.onClick.Invoke();
        Assert.AreEqual(start, Settings.SelectedResolution, "‹ quay lại cỡ cũ");
    }

    [UnityTest]
    public IEnumerator LanguageFromPause_EscStillClosesLayerByLayer()
    {
        try
        {
            yield return LoadGameFromMenu();
            Manager.Pause();
            Manager.OpenSettings();
            yield return new WaitForSecondsRealtime(0.3f);

            Button english = System.Array.Find(Settings.GetComponentsInChildren<Button>(true), b => b.name == "LanguageEnglishButton");
            Assert.IsNotNull(english, "Bảng Settings thiếu nút LanguageEnglishButton" + SetupHint);
            english.onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameLanguage.English, Loc.Current);

            Manager.HandleEscape();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(Settings.IsOpen, "Esc đầu đóng Settings");
            Assert.IsTrue(Manager.IsPaused, "…vẫn đang Pause");

            Manager.HandleEscape();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(Manager.IsPaused, "Esc thứ hai chơi tiếp");
            Assert.AreEqual(1f, Time.timeScale);
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }
}
