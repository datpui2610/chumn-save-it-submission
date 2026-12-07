using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class AudioManager : MonoBehaviour
{
    private readonly SfxThrottle sfxThrottle = new SfxThrottle();

    public static AudioManager Instance;

    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Master Volume")]
    public Slider masterVolumeSlider;

    [Header("SFX Volume")]
    public Slider sfxVolumeSlider;

    [Header("BGM Volume")]
    public Slider bgmVolumeSlider;

    [Header("Audio Source")]
    public AudioSource audioSource;

    [Header("SFX Audio Source")]
    public AudioSource sfxAudioSource;

    [Header("UI Click SFX")]
    public AudioClip clickSFX;

    private const string MasterVolumeKey = "MasterVolume";
    private const string SFXVolumeKey = "SFXVolume";
    private const string BGMVolumeKey = "BGMVolume";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;

        AudioSource[] sources =
            GetComponents<AudioSource>();

        if (audioSource == null && sources.Length > 0)
        {
            audioSource = sources[0];
        }

        if (sfxAudioSource == null && sources.Length > 1)
        {
            sfxAudioSource = sources[1];
        }
    }

    private void Start()
    {
        LoadVolumeSettings();

        FindMainMenuSliders();

        UpdateSliders();

        ConnectSliders();

        SetupMainMenuClickSFX();
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode
    )
    {
        LoadVolumeSettings();

        FindMainMenuSliders();

        UpdateSliders();

        ConnectSliders();

        SetupMainMenuClickSFX();
    }

    private void LoadVolumeSettings()
    {
        float masterVolume =
            PlayerPrefs.GetFloat(
                MasterVolumeKey,
                1f
            );

        float sfxVolume =
            PlayerPrefs.GetFloat(
                SFXVolumeKey,
                1f
            );

        float bgmVolume =
            PlayerPrefs.GetFloat(
                BGMVolumeKey,
                1f
            );

        SetMixerVolume(
            "MasterVolume",
            masterVolume
        );

        SetMixerVolume(
            "SFXVolume",
            sfxVolume
        );

        SetMixerVolume(
            "BGMVolume",
            bgmVolume
        );
    }

    private void FindMainMenuSliders()
    {
        masterVolumeSlider = null;
        sfxVolumeSlider = null;
        bgmVolumeSlider = null;

        Slider[] sliders =
            FindObjectsByType<Slider>(
                FindObjectsInactive.Include
            );

        foreach (Slider slider in sliders)
        {
            if (slider.gameObject.name ==
                "MasterVolumeSlider")
            {
                masterVolumeSlider = slider;
            }

            else if (slider.gameObject.name ==
                     "SFXVolumeSlider")
            {
                sfxVolumeSlider = slider;
            }

            else if (slider.gameObject.name ==
                     "BGMVolumeSlider")
            {
                bgmVolumeSlider = slider;
            }
        }
    }

    private void UpdateSliders()
    {
        float masterVolume =
            PlayerPrefs.GetFloat(
                MasterVolumeKey,
                1f
            );

        float sfxVolume =
            PlayerPrefs.GetFloat(
                SFXVolumeKey,
                1f
            );

        float bgmVolume =
            PlayerPrefs.GetFloat(
                BGMVolumeKey,
                1f
            );

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(
                masterVolume
            );
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.SetValueWithoutNotify(
                sfxVolume
            );
        }

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.SetValueWithoutNotify(
                bgmVolume
            );
        }
    }

    private void ConnectSliders()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged
                .RemoveListener(SetMasterVolume);

            masterVolumeSlider.onValueChanged
                .AddListener(SetMasterVolume);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged
                .RemoveListener(SetSFXVolume);

            sfxVolumeSlider.onValueChanged
                .AddListener(SetSFXVolume);
        }

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.onValueChanged
                .RemoveListener(SetBGMVolume);

            bgmVolumeSlider.onValueChanged
                .AddListener(SetBGMVolume);
        }
    }

    private void SetupMainMenuClickSFX()
    {
        if (clickSFX == null)
        {
            Debug.LogWarning(
                "⚠️ Click SFX chưa được gán trong AudioManager!"
            );

            return;
        }

        EventTrigger[] triggers =
            FindObjectsByType<EventTrigger>(
                FindObjectsInactive.Include
            );

        foreach (EventTrigger trigger in triggers)
        {
            if (!IsMainMenuButton(trigger.gameObject))
                continue;

            EventTrigger.Entry pointerDownEntry = null;

            foreach (EventTrigger.Entry entry in trigger.triggers)
            {
                if (entry.eventID ==
                    EventTriggerType.PointerDown)
                {
                    pointerDownEntry = entry;
                    break;
                }
            }

            if (pointerDownEntry == null)
            {
                pointerDownEntry =
                    new EventTrigger.Entry();

                pointerDownEntry.eventID =
                    EventTriggerType.PointerDown;

                trigger.triggers.Add(
                    pointerDownEntry
                );
            }

            pointerDownEntry.callback.RemoveListener(
                PlayUIClickSFX
            );

            pointerDownEntry.callback.AddListener(
                PlayUIClickSFX
            );
        }
    }

    private bool IsMainMenuButton(
        GameObject obj
    )
    {
        string objectName =
            obj.name;

        return
            objectName == "PlayButton" ||
            objectName == "HowToPlayButton" ||
            objectName == "LoadGameButton" ||
            objectName == "SkinButton" ||
            objectName == "SettingsButton" ||
            objectName == "QuitButton" ||
            objectName == "BackButton" ||
            objectName == "SettingsBackButton";
    }

    private void PlayUIClickSFX(
        BaseEventData data
    )
    {
        PlaySFX(clickSFX);
    }

    public void SetMasterVolume(float value)
    {
        SetMixerVolume(
            "MasterVolume",
            value
        );

        PlayerPrefs.SetFloat(
            MasterVolumeKey,
            value
        );

        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float value)
    {
        SetMixerVolume(
            "SFXVolume",
            value
        );

        PlayerPrefs.SetFloat(
            SFXVolumeKey,
            value
        );

        PlayerPrefs.Save();
    }

    public void SetBGMVolume(float value)
    {
        SetMixerVolume(
            "BGMVolume",
            value
        );

        PlayerPrefs.SetFloat(
            BGMVolumeKey,
            value
        );

        PlayerPrefs.Save();
    }

    private void SetMixerVolume(
        string parameterName,
        float value
    )
    {
        if (audioMixer == null)
        {
            Debug.LogWarning(
                "⚠️ Audio Mixer chưa được gán!"
            );

            return;
        }

        value =
            Mathf.Clamp01(value);

        float volume;

        if (value <= 0.0001f)
        {
            volume = -80f;
        }
        else
        {
            volume =
                Mathf.Log10(value) * 20f;
        }

        audioMixer.SetFloat(
            parameterName,
            volume
        );
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxAudioSource == null)
        {
            Debug.LogWarning(
                "⚠️ SFX Audio Source chưa được gán!"
            );

            return;
        }

        if (clip == null)
        {
            Debug.LogWarning(
                "⚠️ AudioClip đang bị null!"
            );

            return;
        }

        if (!sfxThrottle.ShouldPlay(clip, Time.frameCount))
            return;

        sfxAudioSource.PlayOneShot(
            clip
        );
    }

    public void RefreshSliders()
    {
        FindMainMenuSliders();

        UpdateSliders();

        ConnectSliders();

        SetupMainMenuClickSFX();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
}