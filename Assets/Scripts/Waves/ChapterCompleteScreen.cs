using TMPro;
using UnityEngine;

public class ChapterCompleteScreen : MonoBehaviour
{
    [SerializeField] private GameObject completePanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private GameManager gameManager;

    private int chapterIndex;
    private bool nextClicked;

    public bool IsShowing { get; private set; }

    public static string FormatReward(int stars)
    {
        return stars > 0 ? Loc.Format("complete.reward", stars) : "";
    }

    private void Awake()
    {
        if (gameManager == null)
            gameManager = GetComponent<GameManager>();

        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        if (completePanel != null)
            completePanel.SetActive(false);
    }

    public void Show(string title, string subtitle, int completedChapterIndex)
    {
        if (titleText != null) titleText.text = title;
        if (subtitleText != null) subtitleText.text = subtitle;

        chapterIndex = completedChapterIndex;
        nextClicked = false;
        IsShowing = true;
        RunCarryOver.SaveCurrent(chapterIndex + 1);
        Time.timeScale = 0f;

        if (completePanel != null)
            completePanel.SetActive(true);
    }

    public void Hide()
    {
        IsShowing = false;

        if (completePanel != null)
            completePanel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void NextChapter()
    {
        if (!IsShowing || nextClicked)
            return;

        nextClicked = true;
        ChapterRun.Select(chapterIndex + 1);
        SceneFader.LoadScene("Game");
    }

    public void QuitToMainMenu()
    {
        if (gameManager != null)
            gameManager.QuitToMainMenu();
        else
            SceneFader.LoadScene("MainMenu");
    }
}
