using TMPro;
using UnityEngine;

public class VictoryScreen : MonoBehaviour
{
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private GameManager gameManager;

    public bool IsShowing { get; private set; }

    public static bool ShouldShow(int wave, int finalLastWave, bool alreadyShown)
    {
        return !alreadyShown && wave == finalLastWave;
    }

    private void Awake()
    {
        if (gameManager == null)
            gameManager = GetComponent<GameManager>();

        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        if (victoryPanel != null)
            victoryPanel.SetActive(false);
    }

    public void Show(string title, string subtitle)
    {
        if (titleText != null) titleText.text = title;
        if (subtitleText != null) subtitleText.text = subtitle;

        IsShowing = true;
        Time.timeScale = 0f;

        if (victoryPanel != null)
            victoryPanel.SetActive(true);
    }

    public void KeepPlaying()
    {
        if (!IsShowing)
            return;

        IsShowing = false;

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void QuitToMainMenu()
    {
        if (gameManager != null)
            gameManager.QuitToMainMenu();
        else
            SceneFader.LoadScene("MainMenu");
    }
}
