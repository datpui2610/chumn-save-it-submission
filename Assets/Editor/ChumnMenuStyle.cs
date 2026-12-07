using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnMenuStyle
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string BestWavePillName = "BestWavePill";

    private static readonly string[] MenuButtons = { "PlayButton", "HowToPlayButton", "SettingsButton", "QuitButton" };

    private static readonly Vector2 BestWavePillSize = new Vector2(380f, 52f);
    private static readonly Vector2 BestWavePosition = new Vector2(-60f, -24f);

    [MenuItem("Tools/Chumn UI/Style Menu + Intro Buttons")]
    private static void StyleMenu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ChumnUiTheme.ResetWarnings();

        if (Run())
            ChumnIntroSetup.Run();
    }

    public static bool Run()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null)
        {
            Debug.LogError("[Chumn UI] Không tìm thấy " + MainMenuScenePath);
            return false;
        }

        GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChumnOverlayStyle.SettingsPrefabPath);
        if (settingsPrefab == null)
            settingsPrefab = ChumnOverlayStyle.BuildSettingsPrefab();

        Scene menuScene = SceneManager.GetSceneByPath(MainMenuScenePath);
        bool openedByTool = !menuScene.isLoaded;
        if (openedByTool) menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);

        GameObject[] roots = menuScene.GetRootGameObjects();
        Canvas canvas = roots.Select(root => root.GetComponentInChildren<Canvas>(true)).FirstOrDefault(found => found != null);
        MainMenuManager menu = roots.Select(root => root.GetComponentInChildren<MainMenuManager>(true)).FirstOrDefault(found => found != null);

        if (canvas == null || menu == null)
        {
            Debug.LogError("[Chumn UI] MainMenu thiếu Canvas / MainMenuManager.");
            if (openedByTool) EditorSceneManager.CloseScene(menuScene, true);
            return false;
        }

        ChumnUiTheme.MatchHeight(canvas);
        FitBackground(canvas.transform);
        StyleMenuButtons(canvas.transform);
        ChumnHowToPlaySetup.Apply(menu);

        var menuSo = new SerializedObject(menu);
        menuSo.FindProperty("settingsPanel").objectReferenceValue = ChumnOverlayStyle.PlaceSettings(canvas.transform, settingsPrefab).gameObject;
        menuSo.ApplyModifiedPropertiesWithoutUndo();

        StyleBestWave(canvas.transform, menu);
        ApplyUiFont(canvas.transform);

        EditorSceneManager.MarkSceneDirty(menuScene);
        EditorSceneManager.SaveScene(menuScene);
        if (openedByTool) EditorSceneManager.CloseScene(menuScene, true);

        Debug.Log("[Chumn UI] ✅ Xong! MainMenu, How To Play, Settings dùng chung. Scene MainMenu đã lưu.");
        return true;
    }

    private static void ApplyUiFont(Transform canvas)
    {
        TMP_FontAsset font = ChumnUiTheme.BoldFont;
        if (font == null)
            return;

        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.font == font || text.font == ChumnUiTheme.RegularFont)
                continue;

            text.font = font;
            text.fontSharedMaterial = font.material;
            EditorUtility.SetDirty(text);
        }
    }

    private static void FitBackground(Transform canvas)
    {
        Transform background = canvas.Find("Background");
        Image image = background != null ? background.GetComponent<Image>() : null;
        if (image == null || image.sprite == null)
        {
            Debug.LogWarning("[Chumn UI] MainMenu không có ảnh Background → bỏ qua.");
            return;
        }

        AspectRatioFitter fitter = ChumnUiTheme.GetOrAdd<AspectRatioFitter>(background.gameObject);
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        EditorUtility.SetDirty(fitter);
    }

    private static void StyleMenuButtons(Transform canvas)
    {
        foreach (string name in MenuButtons)
        {
            Transform t = canvas.Find(name);
            Button button = t != null ? t.GetComponent<Button>() : null;
            if (button == null)
            {
                Debug.LogWarning("[Chumn UI] MainMenu không có nút " + name + " → bỏ qua.");
                continue;
            }

            ChumnUiTheme.AddFeedback(button, false, true);

            if (name == "PlayButton")
                ChumnUiTheme.GetOrAdd<UiPulse>(t.gameObject);
        }
    }

    private static void StyleBestWave(Transform canvas, MainMenuManager menu)
    {
        BestWaveText best = canvas.GetComponentInChildren<BestWaveText>(true);
        if (best == null)
        {
            Debug.LogWarning("[Chumn UI] MainMenu thiếu BestWaveText → bỏ qua.");
            return;
        }

        Transform old = canvas.Find(BestWavePillName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var textRect = (RectTransform)best.transform;
        textRect.anchorMin = Vector2.one;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = Vector2.one;
        textRect.anchoredPosition = BestWavePosition;
        textRect.sizeDelta = BestWavePillSize;

        var pillObject = new GameObject(BestWavePillName, typeof(RectTransform));
        pillObject.layer = canvas.gameObject.layer;
        pillObject.transform.SetParent(canvas, false);

        var pillRect = (RectTransform)pillObject.transform;
        pillRect.anchorMin = textRect.anchorMin;
        pillRect.anchorMax = textRect.anchorMax;
        pillRect.pivot = textRect.pivot;
        pillRect.anchoredPosition = textRect.anchoredPosition;
        pillRect.sizeDelta = BestWavePillSize;

        Image pill = pillObject.AddComponent<Image>();
        pill.raycastTarget = false;
        ChumnUiTheme.ApplyKit(pill, "pill");
        ChumnUiTheme.FitBorder(pill);

        TMP_Text text = best.GetComponent<TMP_Text>();
        ChumnUiTheme.StyleText(text, UiPalette.BodySize, true, UiPalette.Text, false);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;

        int firstPanel = Mathf.Min(menu.howToPlayPanel.transform.GetSiblingIndex(), menu.settingsPanel.transform.GetSiblingIndex());
        if (best.transform.GetSiblingIndex() > firstPanel)
            best.transform.SetSiblingIndex(firstPanel);

        pill.transform.SetSiblingIndex(best.transform.GetSiblingIndex());

        var so = new SerializedObject(best);
        so.FindProperty("pill").objectReferenceValue = pillObject;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
