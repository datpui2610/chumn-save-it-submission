using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Button fullscreenOn;
    [SerializeField] private Button fullscreenOff;
    [SerializeField] private Button shakeOn;
    [SerializeField] private Button shakeOff;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button languageVietnamese;
    [SerializeField] private Button languageEnglish;
    [SerializeField] private Button resolutionPrev;
    [SerializeField] private Button resolutionNext;
    [SerializeField] private TMP_Text resolutionValue;

    [SerializeField] private Slider master;
    [SerializeField] private Slider sfx;
    [SerializeField] private Slider bgm;

    [SerializeField] private TMP_Text masterValue;
    [SerializeField] private TMP_Text sfxValue;
    [SerializeField] private TMP_Text bgmValue;

    [SerializeField] private Sprite selectedSprite;
    [SerializeField] private Sprite unselectedSprite;

    private UiPanelTransition transition;

    public bool IsOpen => gameObject.activeSelf && (transition == null || !transition.IsHiding);

    public static string FormatPercent(float value, float min, float max)
    {
        return Mathf.RoundToInt(Mathf.InverseLerp(min, max, value) * 100f) + "%";
    }

    public void Open()
    {
        UiPanelTransition.Show(gameObject);
    }

    public void Close()
    {
        UiPanelTransition.Hide(gameObject);
    }

    private void Awake()
    {
        transition = GetComponent<UiPanelTransition>();

        closeButton.onClick.AddListener(Close);
        fullscreenOn.onClick.AddListener(() => SetFullscreen(true));
        fullscreenOff.onClick.AddListener(() => SetFullscreen(false));
        shakeOn.onClick.AddListener(() => SetCameraShake(true));
        shakeOff.onClick.AddListener(() => SetCameraShake(false));
        if (languageVietnamese != null) languageVietnamese.onClick.AddListener(() => SetLanguage(GameLanguage.Vietnamese));
        if (languageEnglish != null) languageEnglish.onClick.AddListener(() => SetLanguage(GameLanguage.English));
        if (resolutionPrev != null) resolutionPrev.onClick.AddListener(() => StepResolution(-1));
        if (resolutionNext != null) resolutionNext.onClick.AddListener(() => StepResolution(1));

        master.onValueChanged.AddListener(_ => RefreshValues());
        sfx.onValueChanged.AddListener(_ => RefreshValues());
        bgm.onValueChanged.AddListener(_ => RefreshValues());
    }

    private void OnEnable()
    {
        RefreshValues();
        ShowChoice(fullscreenOn, fullscreenOff, Screen.fullScreen);
        ShowChoice(shakeOn, shakeOff, GameSettings.CameraShakeEnabled);
        if (languageVietnamese != null && languageEnglish != null)
            ShowChoice(languageVietnamese, languageEnglish, Loc.Current == GameLanguage.Vietnamese);
        RefreshResolution();
    }

    private Vector2Int[] resolutionOptions;
    private int resolutionIndex;

    public Vector2Int SelectedResolution => resolutionOptions != null && resolutionOptions.Length > 0
        ? resolutionOptions[resolutionIndex] : new Vector2Int(Screen.width, Screen.height);

    private void RefreshResolution()
    {
        if (resolutionValue == null)
            return;

        resolutionOptions = DisplaySettings.GetAvailable();
        resolutionIndex = DisplaySettings.IndexOf(resolutionOptions, DisplaySettings.GetSaved());
        resolutionValue.text = DisplaySettings.Format(SelectedResolution);
    }

    public void StepResolution(int direction)
    {
        if (resolutionOptions == null || resolutionOptions.Length == 0)
            RefreshResolution();
        if (resolutionOptions == null || resolutionOptions.Length == 0)
            return;

        resolutionIndex = DisplaySettings.Step(resolutionIndex, direction, resolutionOptions.Length);
        DisplaySettings.Apply(SelectedResolution);
        resolutionValue.text = DisplaySettings.Format(SelectedResolution);
    }

    private void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreen = fullscreen;
        ShowChoice(fullscreenOn, fullscreenOff, fullscreen);
    }

    private void SetLanguage(GameLanguage language)
    {
        Loc.SetLanguage(language);
        ShowChoice(languageVietnamese, languageEnglish, language == GameLanguage.Vietnamese);
    }

    private void SetCameraShake(bool enabledShake)
    {
        GameSettings.CameraShakeEnabled = enabledShake;
        ShowChoice(shakeOn, shakeOff, enabledShake);
    }

    private void RefreshValues()
    {
        masterValue.text = FormatPercent(master.value, master.minValue, master.maxValue);
        sfxValue.text = FormatPercent(sfx.value, sfx.minValue, sfx.maxValue);
        bgmValue.text = FormatPercent(bgm.value, bgm.minValue, bgm.maxValue);
    }

    public const float UnselectedLabelAlpha = 0.45f;
    public static readonly Color UnselectedImageColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    private void ShowChoice(Button on, Button off, bool isOn)
    {
        StyleChoice(on, isOn);
        StyleChoice(off, !isOn);
    }

    private void StyleChoice(Button button, bool selected)
    {
        Image image = (Image)button.targetGraphic;
        image.sprite = selected ? selectedSprite : unselectedSprite;
        Color imageColor = selected ? Color.white : UnselectedImageColor;
        image.color = imageColor;
        UiButtonFeedback feedback = button.GetComponent<UiButtonFeedback>();
        if (feedback != null)
            feedback.SetBaseColor(imageColor);

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = selected ? UiPalette.Text : new Color(UiPalette.TextMuted.r, UiPalette.TextMuted.g, UiPalette.TextMuted.b, UnselectedLabelAlpha);
    }
}
