using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnChapterSetup
{
    public const string DataFolder = "Assets/Data/Chapters";
    public const string Chapter1Path = DataFolder + "/Chapter1_Belt.asset";
    public const string Chapter2Path = DataFolder + "/Chapter2_Atmosphere.asset";
    public const string Chapter2BackgroundPath = "Assets/Art/Backgrounds/chapter2_atmosphere.png";
    public const string Chapter3Path = DataFolder + "/Chapter3_Landing.asset";
    public const string Chapter3BackgroundPath = "Assets/Art/Backgrounds/chapter3_landing.png";
    private const string FireTrailMaterialPath = "Assets/Art/VFX/M_VFX_Additive.mat";
    private const string ManagerName = "ChapterManager";
    private const string CardName = "ChapterCard";

    private static readonly Vector2 CardPosition = new Vector2(0f, 20f);
    private static readonly Vector2 CardSize = new Vector2(4000f, 360f);
    private const float CardLineY = 180f;
    private static readonly Vector2 CardLineSize = new Vector2(4000f, 8f);
    private static readonly Vector2 NumberPosition = new Vector2(0f, 115f);
    private static readonly Vector2 TitlePosition = new Vector2(0f, 20f);
    private static readonly Vector2 StoryPosition = new Vector2(0f, -100f);
    private static readonly Vector2 LineTextSize = new Vector2(1600f, 44f);
    private static readonly Vector2 TitleTextSize = new Vector2(1600f, 130f);
    private static readonly Color BandColor = new Color(0f, 0f, 0f, 0.55f);

    private static readonly Color ImageTint = new Color(0.7f, 0.7f, 0.7f, 1f);

    [MenuItem("Tools/Chumn Chapter/Setup Chapters")]
    private static void SetupMenu()
    {
        ChumnUiTheme.ResetWarnings();
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Chapter] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        WaveManager waveManager = Object.FindAnyObjectByType<WaveManager>(FindObjectsInactive.Include);
        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>(FindObjectsInactive.Include);
        BackgroundManager background = Object.FindAnyObjectByType<BackgroundManager>(FindObjectsInactive.Include);
        GameManager gameManager = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        ShopManager shop = Object.FindAnyObjectByType<ShopManager>(FindObjectsInactive.Include);

        if (waveManager == null || spawner == null || background == null || gameManager == null || shop == null || shop.shopPanel == null)
        {
            Debug.LogError("[Chumn Chapter] Không tìm thấy WaveManager / MeteorSpawner / BackgroundManager / GameManager / ShopPanel. Mở scene Game rồi chạy lại.");
            return false;
        }

        ChapterData[] chapters = CreateChapterFiles(background);
        SetupTiledBackground(background, chapters);
        ChapterCard card = BuildCard(shop.shopPanel.transform);
        ChapterManager manager = FindOrCreateManager(waveManager.gameObject.scene);

        var managerSo = new SerializedObject(manager);
        SerializedProperty list = managerSo.FindProperty("chapters");
        list.arraySize = chapters.Length;
        for (int i = 0; i < chapters.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = chapters[i];
        managerSo.FindProperty("meteorSpawner").objectReferenceValue = spawner;
        managerSo.FindProperty("backgroundManager").objectReferenceValue = background;
        managerSo.FindProperty("chapterCard").objectReferenceValue = card;
        managerSo.ApplyModifiedPropertiesWithoutUndo();

        Material trail = AssetDatabase.LoadAssetAtPath<Material>(FireTrailMaterialPath);
        if (trail == null)
            ChumnUiTheme.WarnOnce("chapter-trail", "Không thấy " + FireTrailMaterialPath + " → vệt lửa dùng shader sprite mặc định (chạy Tools > Chumn VFX > Setup Plane VFX để tạo).");
        var spawnerSo = new SerializedObject(spawner);
        spawnerSo.FindProperty("fireTrailMaterial").objectReferenceValue = trail;
        spawnerSo.ApplyModifiedPropertiesWithoutUndo();

        VictoryScreen victory = ChumnUiTheme.GetOrAdd<VictoryScreen>(gameManager.gameObject);
        var victorySo = new SerializedObject(victory);
        victorySo.FindProperty("gameManager").objectReferenceValue = gameManager;
        victorySo.ApplyModifiedPropertiesWithoutUndo();

        ChapterCompleteScreen complete = ChumnUiTheme.GetOrAdd<ChapterCompleteScreen>(gameManager.gameObject);
        var completeSo = new SerializedObject(complete);
        completeSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        completeSo.ApplyModifiedPropertiesWithoutUndo();

        SkinApplier skinApplier = ChumnUiTheme.GetOrAdd<SkinApplier>(gameManager.gameObject);
        var skinSo = new SerializedObject(skinApplier);
        SerializedProperty skinList = skinSo.FindProperty("skins");
        SkinData[] skinAssets = ChumnProgressMenuSetup.EnsureSkinAssets();
        skinList.arraySize = skinAssets.Length;
        for (int i = 0; i < skinAssets.Length; i++)
            skinList.GetArrayElementAtIndex(i).objectReferenceValue = skinAssets[i];
        skinSo.ApplyModifiedPropertiesWithoutUndo();

        VolcanoEruptions volcano = ChumnUiTheme.GetOrAdd<VolcanoEruptions>(manager.gameObject);
        var volcanoSo = new SerializedObject(volcano);
        volcanoSo.FindProperty("meteorSpawner").objectReferenceValue = spawner;
        volcanoSo.ApplyModifiedPropertiesWithoutUndo();

        var waveSo = new SerializedObject(waveManager);
        waveSo.FindProperty("chapterManager").objectReferenceValue = manager;
        waveSo.FindProperty("victoryScreen").objectReferenceValue = victory;
        waveSo.FindProperty("completeScreen").objectReferenceValue = complete;
        waveSo.FindProperty("volcano").objectReferenceValue = volcano;
        waveSo.ApplyModifiedPropertiesWithoutUndo();

        if (waveManager.FirstWave != 1)
            Debug.LogWarning("[Chumn Chapter] Wave bắt đầu của WaveManager đang là " + waveManager.FirstWave + " (chỉ để thử nhanh). Nhớ đặt lại 1 trước khi build.");

        EditorSceneManager.MarkSceneDirty(waveManager.gameObject.scene);
        EditorSceneManager.SaveScene(waveManager.gameObject.scene);

        Debug.Log("[Chumn Chapter] ✅ Xong! " + chapters.Length + " chương, ChapterCard, VictoryScreen đã gắn. Scene đã lưu. Chạy tiếp Tools > Chumn UI > Style Pause + Game Over để dựng bảng VictoryPanel.");
        return true;
    }

    private const string OldSecondBackgroundName = "Background 2";
    private const string BackgroundName = "Background";

    private static void SetupTiledBackground(BackgroundManager background, ChapterData[] chapters)
    {
        var sprites = new System.Collections.Generic.List<Sprite>();
        if (background.Background != null) sprites.Add(background.Background.sprite);
        foreach (ChapterData chapter in chapters)
            if (chapter != null) sprites.Add(chapter.Settings.background);

        foreach (Sprite sprite in sprites)
        {
            if (sprite == null) continue;
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;
            if (importer == null) continue;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType == SpriteMeshType.FullRect) continue;

            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        var leftovers = new System.Collections.Generic.List<GameObject>();
        foreach (Transform root in SceneRoots(background.gameObject.scene))
        {
            if (root.name != OldSecondBackgroundName && root.name != BackgroundName) continue;
            if (background.Background != null && root == background.Background.transform) continue;
            leftovers.Add(root.gameObject);
        }
        foreach (GameObject leftover in leftovers)
            Object.DestroyImmediate(leftover);

        if (background.Background != null && background.Background.transform.parent == null)
            background.Background.gameObject.name = BackgroundName;

        if (background.Background != null)
        {
            Transform t = background.Background.transform;
            t.position = new Vector3(0f, t.position.y, t.position.z);
            EditorUtility.SetDirty(t);
        }
    }

    private static System.Collections.Generic.IEnumerable<Transform> SceneRoots(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            yield return go.transform;
    }

    private static ChapterData[] CreateChapterFiles(BackgroundManager background)
    {
        ChumnUiTheme.EnsureFolder(DataFolder);

        Sprite currentBackground = background.Background != null ? background.Background.sprite : null;
        ChapterSettings[] defaults = ChapterSettings.CreateDefaults();
        defaults[0].background = currentBackground;

        ChapterData belt = LoadOrCreate(Chapter1Path, defaults[0]);
        ChapterData atmosphere = LoadOrCreate(Chapter2Path, defaults[1]);
        ChapterData landing = LoadOrCreate(Chapter3Path, defaults[2]);
        MigrateChapterData(belt, defaults[0]);
        MigrateChapterData(atmosphere, defaults[1]);
        MigrateChapterData(landing, defaults[2]);

        AssignBackground(atmosphere, Chapter2BackgroundPath, currentBackground, "chương 2", "nền cũ tô cam đỏ");
        AssignBackground(landing, Chapter3BackgroundPath, currentBackground, "chương 3", "nền cũ tô đỏ tối");

        AssetDatabase.SaveAssets();
        return new[] { belt, atmosphere, landing };
    }

    private static void AssignBackground(ChapterData chapter, string imagePath, Sprite reference, string label, string fallback)
    {
        Sprite image = ImportBackground(imagePath, reference);
        if (image != null && chapter.Settings.background == null)
        {
            var so = new SerializedObject(chapter);
            so.FindProperty("settings.background").objectReferenceValue = image;
            so.FindProperty("settings.backgroundTint").colorValue = ImageTint;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Chumn Chapter] Gán ảnh nền " + label + ": " + imagePath + " (màu nền " + ImageTint + ", chỉnh trong file chương).");
        }
        else if (image == null)
        {
            Debug.Log("[Chumn Chapter] Chưa có " + imagePath + " → " + label + " dùng " + fallback + ".");
        }
    }

    private static void MigrateChapterData(ChapterData data, ChapterSettings defaults)
    {
        if (data == null || data.Settings.schemaVersion >= 4)
            return;

        var so = new SerializedObject(data);
        if (data.Settings.schemaVersion >= 3)
        {
            so.FindProperty("settings.cameraSize").floatValue = defaults.cameraSize;
            so.FindProperty("settings.schemaVersion").intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            Debug.Log("[Chumn Chapter] Bổ sung cameraSize (schemaVersion 4) cho " + data.name);
            return;
        }

        if (data.Settings.schemaVersion < 2)
        {
            so.FindProperty("settings.startCoins").intValue = defaults.startCoins;
            so.FindProperty("settings.starReward").intValue = defaults.starReward;
        }

        so.FindProperty("settings.volcanoEnabled").boolValue = defaults.volcanoEnabled;
        so.FindProperty("settings.eruptionsAtStart").intValue = defaults.eruptionsAtStart;
        so.FindProperty("settings.eruptionsAtEnd").intValue = defaults.eruptionsAtEnd;
        so.FindProperty("settings.stonesPerEruption").intValue = defaults.stonesPerEruption;
        so.FindProperty("settings.cameraSize").floatValue = defaults.cameraSize;
        so.FindProperty("settings.schemaVersion").intValue = 4;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        Debug.Log("[Chumn Chapter] Bổ sung trường mới (schemaVersion 4) cho " + data.name);
    }

    private static ChapterData LoadOrCreate(string path, ChapterSettings settings)
    {
        ChapterData existing = AssetDatabase.LoadAssetAtPath<ChapterData>(path);
        if (existing != null)
            return existing;

        ChapterData data = ChapterData.Create(settings);
        AssetDatabase.CreateAsset(data, path);
        Debug.Log("[Chumn Chapter] Tạo " + path);
        return data;
    }

    private static Sprite ImportBackground(string path, Sprite reference)
    {
        if (!File.Exists(path))
            return null;

        AssetDatabase.ImportAsset(path);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return null;

        var referenceImporter = reference != null
            ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(reference)) as TextureImporter
            : null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = false;
        if (referenceImporter != null)
        {
            importer.spritePixelsPerUnit = referenceImporter.spritePixelsPerUnit;
            importer.maxTextureSize = referenceImporter.maxTextureSize;
            importer.filterMode = referenceImporter.filterMode;
            importer.textureCompression = referenceImporter.textureCompression;
        }

        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static ChapterManager FindOrCreateManager(Scene scene)
    {
        ChapterManager manager = Object.FindAnyObjectByType<ChapterManager>(FindObjectsInactive.Include);
        if (manager != null)
            return manager;

        GameObject go = new GameObject(ManagerName);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go.AddComponent<ChapterManager>();
    }

    private static ChapterCard BuildCard(Transform shopPanel)
    {
        Transform canvas = shopPanel.parent;

        Transform existing = canvas.Find(CardName);
        GameObject root;
        if (existing != null)
        {
            root = existing.gameObject;
            for (int i = existing.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(existing.GetChild(i).gameObject);
        }
        else
        {
            root = new GameObject(CardName, typeof(RectTransform));
            root.layer = canvas.gameObject.layer;
            root.transform.SetParent(canvas, false);
        }

        RectTransform rt = (RectTransform)root.transform;
        Anchor(rt, CardPosition, CardSize);

        Image band = ChumnUiTheme.GetOrAdd<Image>(root);
        band.sprite = null;
        band.color = BandColor;
        band.raycastTarget = false;

        foreach (float y in new[] { CardLineY, -CardLineY })
        {
            Image line = NewRect(y > 0f ? "TopLine" : "BottomLine", rt).gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            ChumnUiTheme.ApplyKit(line, "divider", UiPalette.Neon);
            Anchor(line.rectTransform, new Vector2(0f, y), CardLineSize);
            ChumnUiTheme.FitBorder(line);
        }

        ChapterSettings sample = ChapterSettings.CreateDefaults()[1];

        TMP_Text number = NewText("NumberText", rt, ChapterCard.FormatNumber(sample.chapterNumber), LineTextSize, NumberPosition, UiPalette.BodySize, true, UiPalette.Gold);
        number.characterSpacing = 8f;

        TMP_Text title = NewText("TitleText", rt, sample.title, TitleTextSize, TitlePosition, UiPalette.DisplaySize, true, UiPalette.Neon);
        title.characterSpacing = 6f;

        NewText("StoryText", rt, sample.storyLine, LineTextSize, StoryPosition, UiPalette.BodySize, false, UiPalette.TextMuted);

        CanvasGroup group = ChumnUiTheme.GetOrAdd<CanvasGroup>(root);
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        ChapterCard card = ChumnUiTheme.GetOrAdd<ChapterCard>(root);
        var so = new SerializedObject(card);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("numberText").objectReferenceValue = number;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("storyText").objectReferenceValue = rt.Find("StoryText").GetComponent<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();

        rt.SetAsLastSibling();
        rt.SetSiblingIndex(shopPanel.GetSiblingIndex());

        EditorUtility.SetDirty(root);
        return card;
    }

    private static void Anchor(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static TMP_Text NewText(string name, Transform parent, string content, Vector2 size, Vector2 position, float fontSize, bool bold, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Anchor(rt, position, size);

        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        ChumnUiTheme.StyleText(text, fontSize, bold, color, true);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
