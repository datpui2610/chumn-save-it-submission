using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SettingsVolumeTest
{
    private static readonly string[] Keys = { "MasterVolume", "SFXVolume", "BGMVolume" };
    private readonly float[] saved = new float[3];
    private readonly bool[] had = new bool[3];

    [SetUp]
    public void SetUp()
    {
        for (int i = 0; i < Keys.Length; i++)
        {
            had[i] = PlayerPrefs.HasKey(Keys[i]);
            saved[i] = PlayerPrefs.GetFloat(Keys[i], 1f);
        }
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < Keys.Length; i++)
        {
            if (had[i])
                PlayerPrefs.SetFloat(Keys[i], saved[i]);
            else
                PlayerPrefs.DeleteKey(Keys[i]);
        }

        PlayerPrefs.Save();

        if (AudioManager.Instance != null)
        {
            Object.Destroy(AudioManager.Instance.gameObject);
            AudioManager.Instance = null;
        }
    }

    [UnityTest]
    public IEnumerator SettingsSliders_ChangeMixerVolume()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;

        AudioManager audio = AudioManager.Instance;
        Assert.IsNotNull(audio, "MainMenu thiếu AudioManager");
        Assert.IsNotNull(audio.audioMixer, "AudioManager chưa gán AudioMixer");

        Slider[] sliders = Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (string key in Keys)
        {
            Slider slider = System.Array.Find(sliders, s => s.gameObject.name == key + "Slider");
            Assert.IsNotNull(slider, "Không tìm thấy thanh trượt " + key + "Slider");

            slider.value = 0.5f;
            yield return null;

            Assert.IsTrue(audio.audioMixer.GetFloat(key, out float decibel), "Mixer thiếu tham số " + key);
            Assert.AreEqual(20f * Mathf.Log10(0.5f), decibel, 0.1f, key + ": kéo thanh trượt mà Mixer không đổi");
            Assert.AreEqual(0.5f, PlayerPrefs.GetFloat(key, -1f), 0.001f, key + ": chưa lưu vào PlayerPrefs");
        }
    }

    [UnityTest]
    public IEnumerator BgmSlider_ChangesAudibleMusic()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;

        Slider[] sliders = Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Slider bgm = System.Array.Find(sliders, s => s.gameObject.name == "BGMVolumeSlider");
        Slider master = System.Array.Find(sliders, s => s.gameObject.name == "MasterVolumeSlider");

        master.value = 1f;
        bgm.value = 1f;

        AudioSource music = AudioManager.Instance.audioSource;
        for (float t = 0f; t < 5f && (music == null || !music.isPlaying || music.time < 1f); t += Time.unscaledDeltaTime)
            yield return null;

        Debug.Log($"[SettingsVolumeTest] music playing={music != null && music.isPlaying} time={(music != null ? music.time : -1f):F2} " +
                  $"group={(music != null && music.outputAudioMixerGroup != null ? music.outputAudioMixerGroup.name : "NONE")} " +
                  $"volume={(music != null ? music.volume : -1f)} mute={(music != null && music.mute)} listenerVolume={AudioListener.volume} paused={AudioListener.pause}");

        float loud = 0f;
        yield return MeasureLoudness(v => loud = v);

        bgm.value = 0.05f;
        yield return new WaitForSecondsRealtime(0.3f);
        float quiet = 0f;
        yield return MeasureLoudness(v => quiet = v);

        Debug.Log($"[SettingsVolumeTest] loudness BGM=1: {loud:F5} | BGM=0.05: {quiet:F5}");
        Assert.Greater(loud, 0.0001f, "Không nghe thấy nhạc menu ở AudioListener");
        Assert.Less(quiet, loud * 0.5f, "Kéo thanh BGM xuống mà nhạc nghe thật không nhỏ đi");
    }

    [UnityTest]
    public IEnumerator SettingsSliders_WorkAfterReturningFromGame()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
        SceneManager.LoadScene("Game");
        yield return new WaitForSecondsRealtime(1f);
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;

        Assert.AreEqual(1, Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length, "Có hơn 1 AudioManager");

        Slider master = System.Array.Find(
            Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            s => s.gameObject.name == "MasterVolumeSlider");

        master.value = 0.25f;
        yield return null;

        Assert.IsTrue(AudioManager.Instance.audioMixer.GetFloat("MasterVolume", out float decibel));
        Debug.Log($"[SettingsVolumeTest] sau khi về menu: Master 0.25 → {decibel:F2} dB");
        Assert.AreEqual(20f * Mathf.Log10(0.25f), decibel, 0.1f, "Về menu sau khi chơi: kéo Master mà Mixer không đổi");
    }

    [UnityTest]
    public IEnumerator SettingsSliders_ReceivePointer()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;

        Object.FindFirstObjectByType<MainMenuManager>().OpenSettings();
        yield return null;
        yield return null;

        EventSystem events = EventSystem.current;
        Assert.IsNotNull(events, "MainMenu thiếu EventSystem");

        foreach (string key in Keys)
        {
            Slider slider = System.Array.Find(
                Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                s => s.gameObject.name == key + "Slider");

            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, slider.handleRect.position);
            var pointer = new PointerEventData(events) { position = screen };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            events.RaycastAll(pointer, hits);

            string top = hits.Count > 0 ? hits[0].gameObject.name : "(không trúng gì)";
            Debug.Log($"[SettingsVolumeTest] {key}Slider active={slider.gameObject.activeInHierarchy} handle@{screen} → trúng: {top}" +
                      $" | tất cả: {string.Join(", ", hits.ConvertAll(h => h.gameObject.name))}");

            Assert.IsTrue(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(slider.transform),
                key + "Slider: chuột không chạm được vào thanh trượt (bị \"" + top + "\" che)");
        }
    }

    private static IEnumerator MeasureLoudness(System.Action<float> result)
    {
        float[] samples = new float[1024];
        float total = 0f;
        int frames = 0;

        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            AudioListener.GetOutputData(samples, 0);

            float sum = 0f;
            foreach (float s in samples)
                sum += s * s;

            total += Mathf.Sqrt(sum / samples.Length);
            frames++;
            yield return null;
        }

        result(frames > 0 ? total / frames : 0f);
    }

    [UnityTest]
    public IEnumerator LanguageButtons_SwitchAndRemember()
    {
        try
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            Object.FindFirstObjectByType<MainMenuManager>().OpenSettings();
            yield return new WaitForSecondsRealtime(0.3f);

            SettingsMenu settings = Object.FindFirstObjectByType<SettingsMenu>(FindObjectsInactive.Include);
            Button vietnamese = FindButton(settings, "LanguageVietnameseButton");
            Button english = FindButton(settings, "LanguageEnglishButton");
            TMPro.TMP_Text title = settings.transform.Find("Panel/SettingsTitle").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(Loc.Resolve(Loc.Table, "settings.title", GameLanguage.Vietnamese), title.text, "Mặc định tiếng Việt");

            english.onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameLanguage.English, Loc.Current);
            Assert.AreEqual("SETTINGS", title.text, "Bấm ENGLISH → tiêu đề đổi ngay");
            Assert.AreEqual("btn_cyan", ((Image)english.targetGraphic).sprite.name, "Nút đang chọn sáng");
            Assert.AreNotEqual("btn_cyan", ((Image)vietnamese.targetGraphic).sprite.name);

            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            Assert.AreEqual(GameLanguage.English, Loc.Current, "Nạp lại scene vẫn nhớ tiếng Anh");

            Object.FindFirstObjectByType<MainMenuManager>().OpenSettings();
            yield return new WaitForSecondsRealtime(0.3f);
            settings = Object.FindFirstObjectByType<SettingsMenu>(FindObjectsInactive.Include);
            FindButton(settings, "LanguageVietnameseButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(Loc.Resolve(Loc.Table, "settings.title", GameLanguage.Vietnamese), settings.transform.Find("Panel/SettingsTitle").GetComponent<TMPro.TMP_Text>().text);
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }

    private static Button FindButton(SettingsMenu settings, string name)
    {
        Button button = System.Array.Find(settings.GetComponentsInChildren<Button>(true), b => b.name == name);
        Assert.IsNotNull(button, "Bảng Settings thiếu nút " + name + " — chạy Tools > Chumn UI > Style Pause + Game Over");
        return button;
    }
}
