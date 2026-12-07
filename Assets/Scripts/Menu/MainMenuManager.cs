using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject howToPlayPanel;
    public GameObject settingsPanel;
    public GameObject chapterSelectPanel;
    public GameObject skinPanel;
    public GameObject saveSlotPanel;
    public GameObject codePanel;

    [Header("Save")]
    [SerializeField] private CanvasGroup loadGameGroup;
    [SerializeField] private SaveSlotLabel slotLabel;

    private void Start()
    {
        ChapterRun.Clear();
        RefreshSaveState();
    }

    public void RefreshSaveState()
    {
        if (loadGameGroup != null)
        {
            bool hasSave = GameSave.HasAnyData();
            loadGameGroup.alpha = hasSave ? 1f : SaveSlotPanel.DisabledAlpha;
            loadGameGroup.interactable = hasSave;
            loadGameGroup.blocksRaycasts = hasSave;
        }

        if (slotLabel != null)
            slotLabel.Refresh();
    }

    public void OpenNewGame()
    {
        OpenSaveSlots(SaveSlotMode.NewGame);
    }

    public void OpenLoadGame()
    {
        OpenSaveSlots(SaveSlotMode.LoadGame);
    }

    private void OpenSaveSlots(SaveSlotMode mode)
    {
        if (saveSlotPanel == null)
        {
            PlayGame();
            return;
        }

        saveSlotPanel.GetComponent<SaveSlotPanel>().Open(mode);
    }

    public void CloseSaveSlots()
    {
        UiPanelTransition.Hide(saveSlotPanel);
    }

    public void StartNewGame(int slot)
    {
        if (SceneFader.IsBusy)
            return;

        GameSave.StartNew(slot);
        StartChapter(0);
    }

    public void LoadSlot(int slot)
    {
        GameSave.SelectSlot(slot);
        CloseSaveSlots();
        PlayGame();
    }

    public void OpenCodes()
    {
        UiPanelTransition.Show(codePanel);
    }

    public void CloseCodes()
    {
        UiPanelTransition.Hide(codePanel);
    }

    public void PlayGame()
    {
        if (chapterSelectPanel == null)
        {
            StartChapter(0);
            return;
        }

        UiPanelTransition.Show(chapterSelectPanel);
    }

    public void StartChapter(int index)
    {
        ChapterRun.Select(index);

        SceneFader.LoadScene(
            GetChapterSceneName(
                index,
                IntroState.HasSeen,
                Application.CanStreamedLevelBeLoaded("Intro")
            )
        );
    }

    public void StartEndless(int finalChapterIndex)
    {
        ChapterRun.SelectEndless(finalChapterIndex);
        SceneFader.LoadScene("Game");
    }

    public static string GetChapterSceneName(int index, bool introSeen, bool introAvailable)
    {
        return index == 0
            ? GetPlaySceneName(introSeen, introAvailable)
            : "Game";
    }

    public static string GetPlaySceneName(bool introSeen, bool introAvailable)
    {
        return !introSeen && introAvailable
            ? "Intro"
            : "Game";
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscape();
        }
    }

    public void HandleEscape()
    {
        if (IsOpen(codePanel))
        {
            CloseCodes();
        }
        else if (IsOpen(settingsPanel))
        {
            CloseSettings();
        }
        else if (IsOpen(skinPanel))
        {
            SkinPanel skins = skinPanel.GetComponent<SkinPanel>();
            if (skins == null || !skins.CloseDetail())
                CloseSkins();
        }
        else if (IsOpen(chapterSelectPanel))
        {
            CloseChapterSelect();
        }
        else if (IsOpen(saveSlotPanel))
        {
            if (!saveSlotPanel.GetComponent<SaveSlotPanel>().CloseConfirm())
                CloseSaveSlots();
        }
        else if (IsOpen(howToPlayPanel))
        {
            CloseHowToPlay();
        }
    }

    public void OpenSkins()
    {
        UiPanelTransition.Show(skinPanel);
    }

    public void CloseSkins()
    {
        UiPanelTransition.Hide(skinPanel);
    }

    public void CloseChapterSelect()
    {
        UiPanelTransition.Hide(chapterSelectPanel);
    }

    public void OpenHowToPlay()
    {
        UiPanelTransition.Show(howToPlayPanel);
    }

    public void CloseHowToPlay()
    {
        UiPanelTransition.Hide(howToPlayPanel);
    }

    public void OpenSettings()
    {
        UiPanelTransition.Show(settingsPanel);
    }

    public void CloseSettings()
    {
        UiPanelTransition.Hide(settingsPanel);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private static bool IsOpen(GameObject panel)
    {
        if (panel == null || !panel.activeSelf)
            return false;

        UiPanelTransition transition = panel.GetComponent<UiPanelTransition>();
        return transition == null || !transition.IsHiding;
    }
}
