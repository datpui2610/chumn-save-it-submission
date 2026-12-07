using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class ChumnIntroSetup
{
    [MenuItem("Tools/Chumn Intro/Reset Intro")]
    private static void ResetIntro()
    {
        IntroState.ResetSeen();
        Debug.Log("[Chumn Intro] Đã xóa cờ \"đã xem intro\" → bấm PLAY ở MainMenu sẽ chiếu lại intro từ đầu (BestWave, âm lượng giữ nguyên).");
    }

    private const string ScenePath = "Assets/Scenes/Intro.unity";
    private const string FontFolder = "Assets/Fonts";

    private const string IntroArtFolder = "Assets/Art/Intro";
    private const int IntroImageCount = 5;

    private const string ShipPath = "Assets/Art/Ship/SpaceShip.png";
    private const string ChumnAttackPath = "Assets/Art/Player/Sprites/ChatGPT Image 17_01_59 8 thg 9, 2026.png";
    private const string ChumnSwordSpriteName = "ChatGPT Image 17_01_59 8 thg 9, 2026_1";
    private const string ChumnReadySpriteName = "ChatGPT Image 17_01_59 8 thg 9, 2026_0";
    private const string MeteorSheetPath = "Assets/Art/Meteors/MenuGame.png";
    private static readonly string[] MeteorSpriteNames = { "MenuGame_12", "MenuGame_14", "MenuGame_20" };

    private static readonly Vector2 PanelPosition = new Vector2(0f, 50f);
    private static readonly Vector2 PanelSize = new Vector2(1440f, 810f);

    [MenuItem("Tools/Chumn Intro/Setup Intro Scene")]
    private static void SetupIntroScene()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Intro] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("[Chumn Intro] Đã hủy — không thay đổi gì.");
            return false;
        }

        string previousScene = SceneManager.GetActiveScene().path;

        TMP_FontAsset font = GetOrCreateDynamicFont();
        Sprite ship = LoadAllSprites(ShipPath).OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
        Sprite[] chumnFrames = LoadAllSprites(ChumnAttackPath).ToArray();
        Sprite chumnSword = chumnFrames.FirstOrDefault(s => s.name == ChumnSwordSpriteName);
        Sprite chumnReady = chumnFrames.FirstOrDefault(s => s.name == ChumnReadySpriteName);
        Sprite[] meteors = LoadAllSprites(MeteorSheetPath).Where(s => MeteorSpriteNames.Contains(s.name)).ToArray();

        if (font == null || ship == null || chumnSword == null || chumnReady == null || meteors.Length == 0)
        {
            Debug.LogError("[Chumn Intro] Thiếu font hoặc hình (máy bay / Chumn / thiên thạch) — kiểm tra đường dẫn trong ChumnIntroSetup.cs.");
            return false;
        }

        Sprite[] images = ImportIntroImages(out List<string> missing);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        font = GetOrCreateDynamicFont();

        CreateCamera();
        Transform canvas = CreateCanvas();

        TMP_Text title = CreateText(canvas, "Title", font, IntroStory.Title, 40, new Vector2(0f, 1f), new Vector2(510f, -45f), new Vector2(900f, 60f), TextAlignmentOptions.Left, Color.white);
        TMP_Text hint = CreateText(canvas, "Hint", font, IntroStory.HintText, 26, new Vector2(1f, 1f), new Vector2(-210f, -45f), new Vector2(300f, 50f), TextAlignmentOptions.Right, new Color(1f, 1f, 1f, 0.6f));

        RectTransform panel = CreatePanel(canvas, out Image illustration, out RectTransform effectsLayer, out Image panelFade);

        TMP_Text caption = CreateText(canvas, "Caption", font, "", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -415f), new Vector2(1300f, 110f), TextAlignmentOptions.Center, Color.white);
        Button prev = CreateTextButton(canvas, "PrevButton", font, IntroStory.PrevText, new Vector2(0f, 0f), new Vector2(150f, 60f), new Vector2(220f, 70f), out _);
        Button next = CreateTextButton(canvas, "NextButton", font, IntroStory.NextText, new Vector2(1f, 0f), new Vector2(-150f, 60f), new Vector2(260f, 70f), out TMP_Text nextLabel);

        Image screenFade = CreateFullScreenImage(canvas, "ScreenFade", new Color(0f, 0f, 0f, 0f));

        CreateEventSystem();

        GameObject directorObject = new GameObject("IntroDirector");
        IntroDirector director = directorObject.AddComponent<IntroDirector>();

        var so = new SerializedObject(director);
        SetBeats(so.FindProperty("beats"), IntroStory.CreateBeats(), images);
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("captionText").objectReferenceValue = caption;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("nextLabel").objectReferenceValue = nextLabel;
        so.FindProperty("prevButton").objectReferenceValue = prev;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("illustration").objectReferenceValue = illustration;
        so.FindProperty("effectsLayer").objectReferenceValue = effectsLayer;
        so.FindProperty("panelFade").objectReferenceValue = panelFade;
        so.FindProperty("screenFade").objectReferenceValue = screenFade;
        SetSprites(so.FindProperty("meteorSprites"), meteors);
        so.FindProperty("shipSprite").objectReferenceValue = ship;
        so.FindProperty("chumnSwordSprite").objectReferenceValue = chumnSword;
        so.FindProperty("chumnReadySprite").objectReferenceValue = chumnReady;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (font == null || title.font != font)
        {
            Debug.LogError("[Chumn Intro] Chữ Intro không dùng được font tiếng Việt " + ChumnUiTheme.BoldFontPath + " → chạy lại tool.");
            return false;
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();

        if (!string.IsNullOrEmpty(previousScene) && previousScene != ScenePath)
        {
            EditorSceneManager.OpenScene(previousScene);
        }

        if (missing.Count > 0)
        {
            Debug.LogWarning("[Chumn Intro] ⚠️ Thiếu tranh: " + string.Join(", ", missing) +
                             " — khung đó sẽ hiện nền tối. Tạo bằng ChatGPT (WORKING/intro-image-prompts_v01.md), bỏ vào " +
                             IntroArtFolder + " rồi chạy lại tool.");
        }

        Debug.Log("[Chumn Intro] ✅ Xong! Đã dựng scene Intro kiểu SFH1 (" + (IntroImageCount - missing.Count) + "/" + IntroImageCount + " tranh) và thêm vào Build Settings.");
        return true;
    }

    private static Sprite[] ImportIntroImages(out List<string> missing)
    {
        missing = new List<string>();
        var sprites = new Sprite[IntroImageCount];

        if (!AssetDatabase.IsValidFolder(IntroArtFolder))
        {
            AssetDatabase.CreateFolder("Assets/Art", "Intro");
        }

        for (int i = 0; i < IntroImageCount; i++)
        {
            string path = IntroArtFolder + "/intro_" + (i + 1) + ".png";

            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                missing.Add("intro_" + (i + 1) + ".png");
                continue;
            }

            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        return sprites;
    }

    private static TMP_FontAsset GetOrCreateDynamicFont()
    {
        TMP_FontAsset font = ChumnUiTheme.BoldFont;
        if (font == null)
            Debug.LogError("[Chumn Intro] Chưa có " + ChumnUiTheme.BoldFontPath + " — chạy Tools > Chumn UI > Import UI Kit trước.");

        return font;
    }

    private static void CreateCamera()
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0f, 0f, -10f);

        Camera camera = go.AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;

        go.AddComponent<AudioListener>();
    }

    private static Transform CreateCanvas()
    {
        GameObject go = new GameObject("Canvas");

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        go.AddComponent<GraphicRaycaster>();
        return go.transform;
    }

    private static RectTransform CreatePanel(Transform canvas, out Image illustration, out RectTransform effectsLayer, out Image panelFade)
    {
        RectTransform panel = CreateRect(canvas, "Panel", new Vector2(0.5f, 0.5f), PanelPosition, PanelSize);
        panel.gameObject.AddComponent<RectMask2D>();

        RectTransform illustrationRect = CreateRect(panel, "Illustration", new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
        illustration = illustrationRect.gameObject.AddComponent<Image>();
        illustration.raycastTarget = false;
        AspectRatioFitter fitter = illustrationRect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        effectsLayer = CreateRect(panel, "Effects", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(effectsLayer);

        panelFade = CreateFullScreenImage(panel, "PanelFade", Color.black);

        return panel;
    }

    private static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Image CreateFullScreenImage(Transform parent, string name, Color color)
    {
        RectTransform rect = CreateRect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(rect);

        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, string text, float fontSize,
        Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions alignment, Color color)
    {
        RectTransform rect = CreateRect(parent, name, anchor, position, size);

        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateTextButton(Transform canvas, string name, TMP_FontAsset font, string label,
        Vector2 anchor, Vector2 position, Vector2 size, out TMP_Text labelText)
    {
        RectTransform rect = CreateRect(canvas, name, anchor, position, size);

        Image hitArea = rect.gameObject.AddComponent<Image>();
        hitArea.color = new Color(0f, 0f, 0f, 0f);

        var frameObject = new GameObject("Frame", typeof(RectTransform));
        frameObject.layer = rect.gameObject.layer;
        frameObject.transform.SetParent(rect, false);
        var frameRect = (RectTransform)frameObject.transform;
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.offsetMin = Vector2.zero;
        frameRect.offsetMax = Vector2.zero;

        Image frame = frameObject.AddComponent<Image>();
        frame.raycastTarget = false;
        ChumnUiTheme.ApplyKit(frame, name == "PrevButton" ? "btn_dark" : "btn_cyan");
        ChumnUiTheme.FitBorder(frame);

        labelText = CreateText(rect, "Label", font, label, 36, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center, Color.white);

        rect.gameObject.AddComponent<CanvasGroup>();

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ChumnUiTheme.AddFeedback(button, true, true);

        return button;
    }

    private static void CreateEventSystem()
    {
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }

    private static void SetBeats(SerializedProperty property, IntroBeat[] beats, Sprite[] images)
    {
        property.arraySize = beats.Length;
        for (int i = 0; i < beats.Length; i++)
        {
            SerializedProperty element = property.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("text").stringValue = beats[i].Text;
            element.FindPropertyRelative("action").enumValueIndex = (int)beats[i].Action;
            element.FindPropertyRelative("image").objectReferenceValue = i < images.Length ? images[i] : null;
        }
    }

    private static void SetSprites(SerializedProperty property, Sprite[] sprites)
    {
        property.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static IEnumerable<Sprite> LoadAllSprites(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>();
    }

    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScenePath))
            return;

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
