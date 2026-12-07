using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnPauseSetup
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

    private const string PausePanelName = "PausePanel";
    private const string StatsTextName = "StatsText";
    private const string BestWaveTextName = "BestWaveText";

    private static readonly Vector2 StatsPosition = new Vector2(0f, 100f);
    private static readonly Vector2 StatsSize = new Vector2(900f, 100f);

    private static readonly Vector2 BestWavePosition = new Vector2(0f, -500f);
    private static readonly Vector2 BestWaveSize = new Vector2(600f, 50f);

    [MenuItem("Tools/Chumn UI/Setup Pause + High Score")]
    private static void SetupPauseAndHighScore()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        GameManager gameManager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gameManager == null || gameManager.gameOverPanel == null)
        {
            Debug.LogError("[Chumn UI] Không tìm thấy GameManager / GameOverPanel. Mở scene Game rồi chạy lại.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject gameOverPanel = gameManager.gameOverPanel;

        PauseManager pauseManager = SetupPauseManager(gameManager);
        GameObject pausePanel = CreatePausePanel(gameOverPanel, pauseManager);

        var so = new SerializedObject(pauseManager);
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        so.ApplyModifiedProperties();

        CreateStatsText(gameOverPanel);

        Scene gameScene = gameManager.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);

        bool menuOk = SetupMainMenu();

        Debug.Log(menuOk
            ? "[Chumn UI] ✅ Xong! Đã tạo Pause (Esc), Stats trong Game Over và Best Wave ở Main Menu. 2 scene đã lưu."
            : "[Chumn UI] ⚠️ Pause + Game Over xong, nhưng KHÔNG sửa được Main Menu (xem lỗi phía trên).");
    }

    private static PauseManager SetupPauseManager(GameManager gameManager)
    {
        PauseManager pauseManager = gameManager.GetComponent<PauseManager>();
        if (pauseManager == null) pauseManager = Undo.AddComponent<PauseManager>(gameManager.gameObject);
        return pauseManager;
    }

    private static GameObject CreatePausePanel(GameObject gameOverPanel, PauseManager pauseManager)
    {
        Transform canvas = gameOverPanel.transform.parent;

        Transform old = canvas.Find(PausePanelName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject pausePanel = Object.Instantiate(gameOverPanel, canvas);
        pausePanel.name = PausePanelName;
        pausePanel.SetActive(false);
        pausePanel.transform.SetAsLastSibling();
        Undo.RegisterCreatedObjectUndo(pausePanel, "Create PausePanel");

        Transform clonedStats = pausePanel.transform.Find(StatsTextName);
        if (clonedStats != null) Object.DestroyImmediate(clonedStats.gameObject);

        Transform title = pausePanel.transform.Find("GameOverText");
        if (title != null)
        {
            title.name = "PauseText";
            if (title.TryGetComponent(out TMP_Text titleText)) titleText.text = "PAUSED";
        }

        Transform resume = pausePanel.transform.Find("RestartButton");
        if (resume != null && resume.TryGetComponent(out Button resumeButton))
        {
            resume.name = "ResumeButton";

            for (int i = resumeButton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(resumeButton.onClick, i);
            }
            UnityEventTools.AddPersistentListener(resumeButton.onClick, pauseManager.Resume);

            TMP_Text label = resume.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "RESUME";
        }
        else
        {
            Debug.LogWarning("[Chumn UI] Không thấy RestartButton trong bản sao → hãy tự gán nút RESUME → PauseManager.Resume.");
        }

        return pausePanel;
    }

    private static void CreateStatsText(GameObject gameOverPanel)
    {
        Transform old = gameOverPanel.transform.Find(StatsTextName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        Transform title = gameOverPanel.transform.Find("GameOverText");
        GameObject stats;

        if (title != null)
        {
            stats = Object.Instantiate(title.gameObject, gameOverPanel.transform);
        }
        else
        {
            stats = new GameObject(StatsTextName, typeof(RectTransform));
            stats.transform.SetParent(gameOverPanel.transform, false);
            stats.AddComponent<TextMeshProUGUI>();
        }

        stats.name = StatsTextName;
        Undo.RegisterCreatedObjectUndo(stats, "Create StatsText");

        var rt = (RectTransform)stats.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = StatsPosition;
        rt.sizeDelta = StatsSize;

        TMP_Text text = stats.GetComponent<TMP_Text>();
        text.text = "WAVE 1   |   BEST 1";
        text.fontSize = 32f;
        text.alignment = TextAlignmentOptions.Bottom;
        text.richText = true;

        stats.AddComponent<GameOverStatsUI>();
    }

    private static bool SetupMainMenu()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null)
        {
            Debug.LogError("[Chumn UI] Không tìm thấy " + MainMenuScenePath);
            return false;
        }

        Scene menuScene = SceneManager.GetSceneByPath(MainMenuScenePath);
        bool openedByTool = !menuScene.isLoaded;
        if (openedByTool) menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);

        Canvas canvas = null;
        TMP_Text fontSource = null;

        foreach (GameObject root in menuScene.GetRootGameObjects())
        {
            if (canvas == null) canvas = root.GetComponentInChildren<Canvas>(true);
            if (fontSource == null) fontSource = root.GetComponentInChildren<TMP_Text>(true);
        }

        if (canvas == null)
        {
            Debug.LogError("[Chumn UI] Không tìm thấy Canvas trong MainMenu.");
            if (openedByTool) EditorSceneManager.CloseScene(menuScene, true);
            return false;
        }

        Transform old = canvas.transform.Find(BestWaveTextName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject best = new GameObject(BestWaveTextName, typeof(RectTransform));
        best.transform.SetParent(canvas.transform, false);
        best.transform.SetAsLastSibling();

        var rt = (RectTransform)best.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = BestWavePosition;
        rt.sizeDelta = BestWaveSize;

        TextMeshProUGUI text = best.AddComponent<TextMeshProUGUI>();
        if (fontSource != null && fontSource.font != null)
        {
            text.font = fontSource.font;
        }
        text.text = "BEST WAVE: 1";
        text.fontSize = 30f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        best.AddComponent<BestWaveText>();

        EditorSceneManager.MarkSceneDirty(menuScene);
        EditorSceneManager.SaveScene(menuScene);
        if (openedByTool) EditorSceneManager.CloseScene(menuScene, true);

        return true;
    }
}
