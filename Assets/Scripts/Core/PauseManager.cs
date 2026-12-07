using TMPro;
using UnityEngine;

public class PauseManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private TMP_Text waveLabel;
    [SerializeField] private TMP_Text coinLabel;
    [SerializeField] private SettingsMenu settingsMenu;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    private GameManager gameManager;
    private ShopManager shopManager;
    private WaveManager waveManager;

    private bool isPaused = false;

    public bool IsPaused => isPaused;

    public static string FormatWave(int wave)
    {
        return Loc.Format("pause.wave", wave);
    }

    public static bool ShouldPauseOnFocusLost(bool hasFocus, bool isEditor)
    {
        return !hasFocus && !isEditor;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (ShouldPauseOnFocusLost(hasFocus, Application.isEditor))
        {
            Pause();
        }
    }

    private void OnEnable() { Loc.Changed += OnLanguageChanged; }
    private void OnDisable() { Loc.Changed -= OnLanguageChanged; }

    private void OnLanguageChanged()
    {
        if (isPaused)
            UpdateStats();
    }

    private void Start()
    {
        gameManager =
            FindAnyObjectByType<GameManager>();

        shopManager =
            FindAnyObjectByType<ShopManager>();

        waveManager =
            FindAnyObjectByType<WaveManager>();

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
        else
        {
            Debug.LogError(
                "❌ PauseManager chưa được gán Pause Panel!"
            );
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(pauseKey))
        {
            HandleEscape();
        }
    }

    public void HandleEscape()
    {
        if (settingsMenu != null && settingsMenu.IsOpen)
        {
            settingsMenu.Close();
        }
        else if (isPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (isPaused)
            return;

        if (gameManager != null &&
            !gameManager.IsPlaying())
        {
            return;
        }

        if (shopManager != null &&
            shopManager.IsShopOpen)
        {
            return;
        }

        VictoryScreen victory =
            GetComponent<VictoryScreen>();

        if (victory != null &&
            victory.IsShowing)
        {
            return;
        }

        ChapterCompleteScreen complete =
            GetComponent<ChapterCompleteScreen>();

        if (complete != null &&
            complete.IsShowing)
        {
            return;
        }

        if (FreeSpinScreen.IsAnyShowing)
        {
            return;
        }

        isPaused = true;

        UpdateStats();

        if (pausePanel != null)
        {
            UiPanelTransition.Show(pausePanel);
        }

        Time.timeScale = 0f;
    }

    public void Resume()
    {
        if (!isPaused)
            return;

        isPaused = false;

        if (settingsMenu != null && settingsMenu.IsOpen)
        {
            settingsMenu.Close();
        }

        if (pausePanel != null)
        {
            UiPanelTransition.Hide(pausePanel);
        }

        Time.timeScale = 1f;
    }

    public void OpenSettings()
    {
        if (settingsMenu != null)
        {
            settingsMenu.Open();
        }
    }

    private void UpdateStats()
    {
        if (waveLabel != null && waveManager != null)
        {
            waveLabel.text = FormatWave(waveManager.CurrentWave);
        }

        if (coinLabel != null && CoinManager.Instance != null)
        {
            coinLabel.text = CoinHudDisplay.FormatCoins(CoinManager.Instance.CurrentCoins);
        }
    }
}
