using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnProgressMenuSetup
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    public const string SkinFolder = "Assets/Data/Skins";
    public const string ResourcesFolder = "Assets/Resources";
    public const string SkinMaterialPath = ResourcesFolder + "/SkinHueShift.mat";
    private const string ChumnPreviewPath = "Assets/Art/Player/Sprites/Run/run_0.png";
    private const string ShipSpritePath = "Assets/Art/Ship/SpaceShip.png";

    private const string ChapterPanelName = "ChapterSelectPanel";
    private const string SkinPanelName = "SkinPanel";
    private const string SkinButtonName = "SkinButton";

    private static readonly string[] MenuColumnButtons = { "LoadGameButton", SkinButtonName, "HowToPlayButton", "SettingsButton", "QuitButton" };

    private const float FrameBorderScale = 1.5f;
    private const float ButtonLabelInset = 36f;

    private static readonly Vector2 ChapterFrameSize = new Vector2(1200f, 800f);
    private static readonly Vector2 ChapterTitlePosition = new Vector2(0f, 330f);
    private static readonly Vector2 ChapterTitleSize = new Vector2(900f, 80f);
    private static readonly Vector2 ChapterStarPosition = new Vector2(0f, -345f);
    private static readonly Vector2 ChapterStarSize = new Vector2(500f, 50f);
    private static readonly Vector2 ChapterClosePosition = new Vector2(524f, 324f);
    private static readonly Vector2 CloseSize = new Vector2(72f, 72f);
    private static readonly Vector2 ChapterCardSize = new Vector2(360f, 440f);
    private static readonly float[] ChapterCardX = { -380f, 0f, 380f };
    private const float ChapterCardY = 10f;
    private static readonly Vector2 EndlessButtonPosition = new Vector2(0f, -266f);
    private static readonly Vector2 EndlessButtonSize = new Vector2(480f, 64f);
    private static readonly Vector2 CardNumberPosition = new Vector2(0f, 175f);
    private static readonly Vector2 CardNameSize = new Vector2(340f, 50f);
    private static readonly Vector2 CardTitlePosition = new Vector2(0f, 125f);
    private static readonly Vector2 CardPreviewPosition = new Vector2(0f, 10f);
    private static readonly Vector2 CardPreviewSize = new Vector2(320f, 170f);
    private static readonly Vector2 CardStatusPosition = new Vector2(0f, -120f);
    private static readonly Vector2 CardStatusSize = new Vector2(340f, 80f);
    private static readonly Vector2 CardCheckPosition = new Vector2(112f, 76f);
    private static readonly Vector2 CardCheckSize = new Vector2(100f, 40f);
    private static readonly Vector2 CardLockedBandSize = new Vector2(320f, 60f);
    private static readonly Vector2 CardLockedLabelSize = new Vector2(300f, 50f);

    private static readonly Vector2 SkinFrameSize = new Vector2(1400f, 760f);
    private static readonly Vector2 SkinTitlePosition = new Vector2(0f, 310f);
    private static readonly Vector2 SkinTabSize = new Vector2(280f, 70f);
    private static readonly Vector2 ChumnTabPosition = new Vector2(-160f, 230f);
    private static readonly Vector2 ShipTabPosition = new Vector2(160f, 230f);
    private static readonly Vector2 SkinCardSize = new Vector2(300f, 380f);
    private static readonly float[] SkinCardX = { -495f, -165f, 165f, 495f };
    private const float SkinCardY = -40f;
    private static readonly Vector2 SkinPreviewPosition = SkinPanel.GetPreviewBox(SkinTarget.Chumn).position;
    private static readonly Vector2 SkinPreviewSize = SkinPanel.GetPreviewBox(SkinTarget.Chumn).size;
    private static readonly Vector2 SkinNamePosition = new Vector2(0f, -70f);
    private static readonly Vector2 SkinPricePosition = new Vector2(0f, -125f);
    private static readonly Vector2 SkinLineSize = new Vector2(280f, 44f);
    private static readonly Vector2 SkinStarPosition = new Vector2(0f, -330f);
    private static readonly Vector2 SkinClosePosition = new Vector2(624f, 304f);
    private static readonly Color EquippedHighlight = new Color(1f, 0.85f, 0.4f, 0.18f);

    private const string StarSpritePath = "Assets/Art/UI/star_icon.png";
    private static readonly Vector2 BalanceIconSize = new Vector2(40f, 40f);
    private const float StarIconRaise = 5f;
    private static readonly Vector2 CardIconSize = new Vector2(34f, 34f);
    private static readonly Vector2 DetailFrameSize = new Vector2(1000f, 600f);
    private static readonly Vector2 DetailFramePosition = new Vector2(0f, -10f);
    private static readonly Vector2 DetailNamePosition = new Vector2(0f, 230f);
    private static readonly Vector2 DetailNameSize = new Vector2(800f, 70f);
    private static readonly Vector2 DetailPerkPosition = new Vector2(0f, -95f);
    private static readonly Vector2 DetailPerkSize = new Vector2(860f, 80f);
    private static readonly Vector2 DetailPricePosition = new Vector2(0f, -160f);
    private static readonly Vector2 DetailPriceSize = new Vector2(500f, 50f);
    private static readonly Vector2 DetailActionPosition = new Vector2(0f, -235f);
    private static readonly Vector2 DetailActionSize = new Vector2(360f, 80f);
    private static readonly Vector2 DetailClosePosition = new Vector2(424f, 214f);

    [MenuItem("Tools/Chumn Chapter/Setup Menu Panels")]
    private static void SetupMenu()
    {
        ChumnUiTheme.ResetWarnings();
        Run();
    }

    public static SkinData[] EnsureSkinAssets()
    {
        ChumnUiTheme.EnsureFolder("Assets/Data");
        ChumnUiTheme.EnsureFolder(SkinFolder);

        Sprite chumnPreview = AssetDatabase.LoadAssetAtPath<Sprite>(ChumnPreviewPath);
        Sprite shipPreview = AssetDatabase.LoadAllAssetsAtPath(ShipSpritePath)
            .OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height)
            .FirstOrDefault();

        if (chumnPreview == null) ChumnUiTheme.WarnOnce("skin-chumn-preview", "Không thấy " + ChumnPreviewPath + " → skin Chumn chưa có hình xem trước.");
        if (shipPreview == null) ChumnUiTheme.WarnOnce("skin-ship-preview", "Không thấy sprite trong " + ShipSpritePath + " → skin phi thuyền chưa có hình xem trước.");

        SkinSettings[] defaults = SkinSettings.CreateDefaults();
        var result = new SkinData[defaults.Length];

        for (int i = 0; i < defaults.Length; i++)
        {
            string path = SkinFolder + "/" + defaults[i].skinId + ".asset";
            SkinData existing = AssetDatabase.LoadAssetAtPath<SkinData>(path);

            if (existing == null)
            {
                defaults[i].previewSprite = defaults[i].target == SkinTarget.Chumn ? chumnPreview : shipPreview;
                existing = SkinData.Create(defaults[i]);
                AssetDatabase.CreateAsset(existing, path);
                Debug.Log("[Chumn Chapter] Tạo " + path);
            }
            else if (existing.Settings.previewSprite == null)
            {
                var so = new SerializedObject(existing);
                so.FindProperty("settings.previewSprite").objectReferenceValue = defaults[i].target == SkinTarget.Chumn ? chumnPreview : shipPreview;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            result[i] = existing;
        }

        EnsureSkinMaterial();
        AssetDatabase.SaveAssets();
        return result;
    }

    private static void EnsureSkinMaterial()
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(SkinMaterialPath) != null)
            return;

        Shader shader = Shader.Find(SkinMaterials.ShaderName);
        if (shader == null)
        {
            Debug.LogError("[Chumn Chapter] Không thấy shader " + SkinMaterials.ShaderName + " (Assets/Shaders/SpriteHueShift.shader có lỗi compile?).");
            return;
        }

        ChumnUiTheme.EnsureFolder(ResourcesFolder);
        AssetDatabase.CreateAsset(new Material(shader), SkinMaterialPath);
        Debug.Log("[Chumn Chapter] Tạo " + SkinMaterialPath);
    }

    internal static ChapterData[] LoadChapters()
    {
        return new[] { ChumnChapterSetup.Chapter1Path, ChumnChapterSetup.Chapter2Path, ChumnChapterSetup.Chapter3Path }
            .Select(path => AssetDatabase.LoadAssetAtPath<ChapterData>(path))
            .Where(chapter => chapter != null)
            .ToArray();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Chapter] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null)
        {
            Debug.LogError("[Chumn Chapter] Không tìm thấy " + MainMenuScenePath);
            return false;
        }

        ChapterData[] chapters = LoadChapters();
        if (chapters.Length == 0)
        {
            Debug.LogError("[Chumn Chapter] Thiếu file chương → chạy Tools > Chumn Chapter > Setup Chapters (scene Game) trước.");
            return false;
        }

        SkinData[] skins = EnsureSkinAssets();

        Scene menuScene = SceneManager.GetSceneByPath(MainMenuScenePath);
        bool openedByTool = !menuScene.isLoaded;
        if (openedByTool) menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);

        GameObject[] roots = menuScene.GetRootGameObjects();
        Canvas canvas = roots.Select(root => root.GetComponentInChildren<Canvas>(true)).FirstOrDefault(found => found != null);
        MainMenuManager menu = roots.Select(root => root.GetComponentInChildren<MainMenuManager>(true)).FirstOrDefault(found => found != null);

        if (canvas == null || menu == null)
        {
            Debug.LogError("[Chumn Chapter] MainMenu thiếu Canvas / MainMenuManager.");
            if (openedByTool) EditorSceneManager.CloseScene(menuScene, true);
            return false;
        }

        GameObject chapterPanel = BuildChapterPanel(canvas.transform, menu, chapters);
        GameObject skinPanel = BuildSkinPanel(canvas.transform, menu, skins);
        CreateSkinButton(canvas.transform, menu);
        ChumnSaveMenuSetup.Build(canvas.transform, menu, chapters, skins);
        LayoutMenuColumn(canvas.transform);

        var menuSo = new SerializedObject(menu);
        menuSo.FindProperty("chapterSelectPanel").objectReferenceValue = chapterPanel;
        menuSo.FindProperty("skinPanel").objectReferenceValue = skinPanel;
        menuSo.ApplyModifiedPropertiesWithoutUndo();

        KeepBestWaveBelowPanels(canvas.transform, menu);

        EditorSceneManager.MarkSceneDirty(menuScene);
        EditorSceneManager.SaveScene(menuScene);
        if (openedByTool) EditorSceneManager.CloseScene(menuScene, true);

        Debug.Log("[Chumn Chapter] ✅ Xong! Bảng chọn chương + bảng SHOP + nút SHOP ở MainMenu, " + skins.Length + " skin. Scene MainMenu đã lưu.");
        return true;
    }

    private static GameObject BuildChapterPanel(Transform canvas, MainMenuManager menu, ChapterData[] chapters)
    {
        GameObject panel = FindOrCreatePanel(canvas, ChapterPanelName);
        Transform frame = BuildFrame(panel, "ChapterBackdrop", ChapterFrameSize, out CanvasGroup backdrop);

        NewText("Title", frame, "SELECT CHAPTER", ChapterTitleSize, ChapterTitlePosition, UiPalette.TitleSize, true, UiPalette.Neon).characterSpacing = 2f;
        StarAmountLabel starLabel = NewStarAmount("StarBalance", "StarText", frame, ChapterStarPosition, ChapterStarSize, BalanceIconSize, UiPalette.BodySize, UiPalette.Gold);
        TMP_Text stars = starLabel.Text;

        var views = new ChapterSelectPanel.ChapterCardView[chapters.Length];
        for (int i = 0; i < chapters.Length; i++)
        {
            ChapterSettings settings = chapters[i].Settings;
            Button card = NewCardButton("ChapterCard" + (i + 1), frame, ChapterCardSize, new Vector2(ChapterCardX[i], ChapterCardY));
            Transform c = card.transform;

            TMP_Text number = NewText("Number", c, "CHAPTER " + settings.chapterNumber, CardNameSize, CardNumberPosition, UiPalette.BodySize, true, UiPalette.Gold);
            TMP_Text title = NewText("Title", c, settings.title, CardNameSize, CardTitlePosition, UiPalette.BodySize, true, UiPalette.Text);

            Image preview = NewImage("Preview", c, CardPreviewSize, CardPreviewPosition);
            preview.sprite = settings.background;
            preview.preserveAspect = true;
            preview.color = settings.background != null ? Color.white : new Color(0f, 0f, 0f, 0.35f);

            TMP_Text status = NewText("Status", c, "PLAY", CardStatusSize, CardStatusPosition, UiPalette.CaptionSize, true, UiPalette.TextMuted);
            status.textWrappingMode = TextWrappingModes.Normal;

            Image checkBack = NewImage("CheckIcon", c, CardCheckSize, CardCheckPosition);
            checkBack.color = new Color(0f, 0f, 0f, 0.65f);
            NewText("Label", checkBack.transform, "DONE", CardCheckSize, Vector2.zero, UiPalette.CaptionSize, true, UiPalette.Gold);
            GameObject check = checkBack.gameObject;

            Image lockShade = NewImage("LockIcon", c, ChapterCardSize, Vector2.zero);
            lockShade.color = new Color(0f, 0f, 0f, 0.55f);
            Image lockBand = NewImage("LockedBand", lockShade.transform, CardLockedBandSize, CardPreviewPosition);
            lockBand.color = new Color(0f, 0f, 0f, 0.6f);
            NewText("LockedLabel", lockBand.transform, "LOCKED", CardLockedLabelSize, Vector2.zero, UiPalette.BodySize, true, UiPalette.Danger);

            views[i] = new ChapterSelectPanel.ChapterCardView
            {
                button = card,
                titleText = title,
                statusText = status,
                lockIcon = lockShade.gameObject,
                checkIcon = check,
                numberText = number,
            };
        }

        Button endless = NewKitButton("EndlessButton", frame, "btn_gold", "-", EndlessButtonPosition, EndlessButtonSize);
        TMP_Text endlessLabel = endless.GetComponentInChildren<TMP_Text>(true);

        Button close = NewCloseButton("ChapterCloseButton", frame, ChapterClosePosition);
        UnityEventTools.AddPersistentListener(close.onClick, menu.CloseChapterSelect);

        ChapterSelectPanel logic = ChumnUiTheme.GetOrAdd<ChapterSelectPanel>(panel);
        var so = new SerializedObject(logic);
        SetArray(so.FindProperty("chapters"), chapters);
        SerializedProperty cardArray = so.FindProperty("cards");
        cardArray.arraySize = views.Length;
        for (int i = 0; i < views.Length; i++)
        {
            SerializedProperty e = cardArray.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("button").objectReferenceValue = views[i].button;
            e.FindPropertyRelative("titleText").objectReferenceValue = views[i].titleText;
            e.FindPropertyRelative("statusText").objectReferenceValue = views[i].statusText;
            e.FindPropertyRelative("lockIcon").objectReferenceValue = views[i].lockIcon;
            e.FindPropertyRelative("checkIcon").objectReferenceValue = views[i].checkIcon;
            e.FindPropertyRelative("numberText").objectReferenceValue = views[i].numberText;
        }

        so.FindProperty("starText").objectReferenceValue = stars;
        so.FindProperty("starLabel").objectReferenceValue = starLabel;
        so.FindProperty("menu").objectReferenceValue = menu;
        so.FindProperty("endlessButton").objectReferenceValue = endless;
        so.FindProperty("endlessLabel").objectReferenceValue = endlessLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        WireTransition(panel, frame, backdrop);
        panel.SetActive(false);
        return panel;
    }

    private static GameObject BuildSkinPanel(Transform canvas, MainMenuManager menu, SkinData[] skins)
    {
        GameObject panel = FindOrCreatePanel(canvas, SkinPanelName);
        Transform frame = BuildFrame(panel, "SkinBackdrop", SkinFrameSize, out CanvasGroup backdrop);

        NewText("Title", frame, "SHOP", ChapterTitleSize, SkinTitlePosition, UiPalette.TitleSize, true, UiPalette.Neon).characterSpacing = 2f;
        StarAmountLabel starLabel = NewStarAmount("StarBalance", "StarText", frame, SkinStarPosition, ChapterStarSize, BalanceIconSize, UiPalette.BodySize, UiPalette.Gold);
        TMP_Text stars = starLabel.Text;

        Button chumnTab = NewKitButton("ChumnTab", frame, "btn_cyan", "CHUMN", ChumnTabPosition, SkinTabSize);
        Button shipTab = NewKitButton("ShipTab", frame, "btn_dark", "SHIP", ShipTabPosition, SkinTabSize);

        var views = new SkinPanel.SkinCardView[SkinCardX.Length];
        for (int i = 0; i < views.Length; i++)
        {
            Button card = NewCardButton("SkinCard" + (i + 1), frame, SkinCardSize, new Vector2(SkinCardX[i], SkinCardY));
            Transform c = card.transform;

            Image highlight = NewImage("EquippedBadge", c, SkinCardSize, Vector2.zero);
            highlight.color = EquippedHighlight;

            Image preview = NewImage("Preview", c, SkinPreviewSize, SkinPreviewPosition);
            preview.preserveAspect = true;

            TMP_Text nameText = NewText("Name", c, "CLASSIC", SkinLineSize, SkinNamePosition, UiPalette.BodySize, true, UiPalette.Text);
            StarAmountLabel priceLabel = NewStarAmount("PriceGroup", "Price", c, SkinPricePosition, SkinLineSize, CardIconSize, UiPalette.BodySize, UiPalette.Text);

            views[i] = new SkinPanel.SkinCardView
            {
                button = card,
                preview = preview,
                nameText = nameText,
                priceText = priceLabel.Text,
                equippedBadge = highlight.gameObject,
                priceLabel = priceLabel,
            };
        }

        Button close = NewCloseButton("SkinCloseButton", frame, SkinClosePosition);
        UnityEventTools.AddPersistentListener(close.onClick, menu.CloseSkins);

        SkinPanel.DetailView detail = BuildSkinDetail(frame);

        SkinPanel logic = ChumnUiTheme.GetOrAdd<SkinPanel>(panel);
        var so = new SerializedObject(logic);
        SetArray(so.FindProperty("skins"), skins);
        SerializedProperty cardArray = so.FindProperty("cards");
        cardArray.arraySize = views.Length;
        for (int i = 0; i < views.Length; i++)
        {
            SerializedProperty e = cardArray.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("button").objectReferenceValue = views[i].button;
            e.FindPropertyRelative("preview").objectReferenceValue = views[i].preview;
            e.FindPropertyRelative("nameText").objectReferenceValue = views[i].nameText;
            e.FindPropertyRelative("priceText").objectReferenceValue = views[i].priceText;
            e.FindPropertyRelative("equippedBadge").objectReferenceValue = views[i].equippedBadge;
            e.FindPropertyRelative("priceLabel").objectReferenceValue = views[i].priceLabel;
        }

        so.FindProperty("chumnTab").objectReferenceValue = chumnTab;
        so.FindProperty("shipTab").objectReferenceValue = shipTab;
        so.FindProperty("starText").objectReferenceValue = stars;
        so.FindProperty("starLabel").objectReferenceValue = starLabel;

        SerializedProperty d = so.FindProperty("detail");
        d.FindPropertyRelative("root").objectReferenceValue = detail.root;
        d.FindPropertyRelative("nameText").objectReferenceValue = detail.nameText;
        d.FindPropertyRelative("preview").objectReferenceValue = detail.preview;
        d.FindPropertyRelative("perkText").objectReferenceValue = detail.perkText;
        d.FindPropertyRelative("priceText").objectReferenceValue = detail.priceText;
        d.FindPropertyRelative("priceLabel").objectReferenceValue = detail.priceLabel;
        d.FindPropertyRelative("actionButton").objectReferenceValue = detail.actionButton;
        d.FindPropertyRelative("actionLabel").objectReferenceValue = detail.actionLabel;
        d.FindPropertyRelative("closeButton").objectReferenceValue = detail.closeButton;
        so.ApplyModifiedPropertiesWithoutUndo();

        WireTransition(panel, frame, backdrop);
        panel.SetActive(false);
        return panel;
    }

    private static SkinPanel.DetailView BuildSkinDetail(Transform frame)
    {
        RectTransform root = NewRect("SkinDetail", frame, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = UiPalette.Backdrop;
        dim.raycastTarget = true;

        Image box = NewImage("Panel", root, DetailFrameSize, DetailFramePosition);
        ChumnUiTheme.ApplyKit(box, "panel");
        box.pixelsPerUnitMultiplier = FrameBorderScale;
        box.raycastTarget = true;
        Transform p = box.transform;

        TMP_Text nameText = NewText("Name", p, "ROYAL", DetailNameSize, DetailNamePosition, UiPalette.TitleSize, true, UiPalette.Neon);
        Rect previewBox = SkinPanel.GetDetailPreviewBox(SkinTarget.Ship);
        Image preview = NewImage("Preview", p, previewBox.size, previewBox.position);
        preview.preserveAspect = true;

        TMP_Text perk = NewText("Perk", p, "+20 coins after each wave", DetailPerkSize, DetailPerkPosition, UiPalette.BodySize, false, UiPalette.Text);
        perk.textWrappingMode = TextWrappingModes.Normal;

        StarAmountLabel price = NewStarAmount("PriceGroup", "Price", p, DetailPricePosition, DetailPriceSize, BalanceIconSize, UiPalette.BodySize, UiPalette.Gold);

        Button action = NewKitButton("SkinActionButton", p, "btn_green", "BUY", DetailActionPosition, DetailActionSize);
        Button close = NewCloseButton("SkinDetailCloseButton", p, DetailClosePosition);

        root.gameObject.SetActive(false);
        return new SkinPanel.DetailView
        {
            root = root.gameObject,
            nameText = nameText,
            preview = preview,
            perkText = perk,
            priceText = price.Text,
            priceLabel = price,
            actionButton = action,
            actionLabel = action.GetComponentInChildren<TMP_Text>(true),
            closeButton = close,
        };
    }

    internal static StarAmountLabel NewStarAmount(string groupName, string textName, Transform parent, Vector2 position, Vector2 size, Vector2 iconSize, float fontSize, Color color)
    {
        RectTransform group = NewRect(groupName, parent, size, position);
        Image icon = NewImage("StarIcon", group, iconSize, new Vector2(-30f, StarIconRaise));
        icon.sprite = EnsureStarSprite();
        icon.preserveAspect = true;
        TMP_Text text = NewText(textName, group, "0", new Vector2(120f, size.y), new Vector2(20f, 0f), fontSize, true, color);

        StarAmountLabel label = group.gameObject.AddComponent<StarAmountLabel>();
        label.Configure(icon, text);
        return label;
    }

    private static Sprite EnsureStarSprite()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(StarSpritePath);
        if (existing != null)
            return existing;

        var texture = new Texture2D(StarArt.Size, StarArt.Size, TextureFormat.RGBA32, false);
        texture.SetPixels32(StarArt.Paint());
        texture.Apply();
        System.IO.File.WriteAllBytes(StarSpritePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(StarSpritePath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(StarSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(StarSpritePath);
    }

    private const string ShopLabel = "SHOP";
    private const string ShopArtPath = "Assets/Art/UI/btn_shop.png";
    private const string ShopMenuArtPath = "Assets/Art/UI/btn_shop_menu.png";
    private const byte ArtAlphaThreshold = 16;
    private const string ButtonSheetPath = "Assets/Art/UI/Button.png";
    private const string BlankButtonPath = "Assets/Art/UI/btn_blank.png";
    private static readonly RectInt QuitButtonRect = new RectInt(0, 72, 989, 295);
    private const int EraseLeft = 200, EraseRight = 790;
    private const int EraseTopRow = 60, EraseBottomRow = 190;
    private const int CleanColumn = 410;
    private static readonly Vector2 SkinLabelAnchorMin = new Vector2(0.25f, 0.32f);
    private static readonly Vector2 SkinLabelAnchorMax = new Vector2(0.81f, 0.80f);
    private const float SkinLabelSize = 28f;

    private static Color32[] LoadQuitButtonPixels()
    {
        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!File.Exists(ButtonSheetPath) || !sheet.LoadImage(File.ReadAllBytes(ButtonSheetPath)))
            {
                Debug.LogWarning("[Chumn Chapter] Không đọc được " + ButtonSheetPath + " → nút SHOP giữ hình cũ.");
                return null;
            }

            int w = QuitButtonRect.width, h = QuitButtonRect.height;
            Color32[] all = sheet.GetPixels32();
            var crop = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    crop[y * w + x] = all[(QuitButtonRect.y + y) * sheet.width + QuitButtonRect.x + x];
            return crop;
        }
        finally
        {
            Object.DestroyImmediate(sheet);
        }
    }

    private static Sprite SaveButtonSprite(string path, Color32[] pixels, int width, int height)
    {
        var output = new Texture2D(width, height, TextureFormat.RGBA32, false);
        output.SetPixels32(pixels);
        output.Apply();
        File.WriteAllBytes(path, output.EncodeToPNG());
        Object.DestroyImmediate(output);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.spritePixelsPerUnit = 100f;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite EnsureBlankButtonSprite()
    {
        Color32[] crop = LoadQuitButtonPixels();
        if (crop == null)
            return null;

        int w = QuitButtonRect.width, h = QuitButtonRect.height;
        ButtonArt.EraseWithColumn(crop, w, EraseLeft, EraseRight, h - 1 - EraseBottomRow, h - 1 - EraseTopRow, CleanColumn);
        return SaveButtonSprite(BlankButtonPath, crop, w, h);
    }

    private static Sprite EnsureShopButtonSprite()
    {
        if (!File.Exists(ShopArtPath))
            return null;

        Color32[] quit = LoadQuitButtonPixels();
        var art = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (quit == null || !art.LoadImage(File.ReadAllBytes(ShopArtPath)))
            {
                Debug.LogWarning("[Chumn Chapter] Không đọc được " + ShopArtPath + " → nút SHOP dùng khung trống + chữ.");
                return null;
            }

            int w = QuitButtonRect.width, h = QuitButtonRect.height;
            RectInt target = RunFrameSheet.GetOpaqueBounds(quit, w, new RectInt(0, 0, w, h), ArtAlphaThreshold);
            Color32[] artPixels = art.GetPixels32();
            RectInt artBounds = RunFrameSheet.GetOpaqueBounds(artPixels, art.width, new RectInt(0, 0, art.width, art.height), ArtAlphaThreshold);
            if (artBounds.width == 0)
            {
                Debug.LogWarning("[Chumn Chapter] " + ShopArtPath + " trống (nền không trong suốt?) → nút SHOP dùng khung trống + chữ.");
                return null;
            }

            Color32[] canvas = ButtonArt.FitInto(artPixels, art.width, artBounds, w, h, target);
            return SaveButtonSprite(ShopMenuArtPath, canvas, w, h);
        }
        finally
        {
            Object.DestroyImmediate(art);
        }
    }

    private static void StyleShopLabel(Button button, bool showLabel)
    {
        TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
        if (!showLabel)
        {
            foreach (TMP_Text text in labels)
                text.gameObject.SetActive(false);
            return;
        }

        if (labels.Length == 0)
        {
            Debug.LogWarning("[Chumn Chapter] Nút SHOP không có chữ TMP con → chỉ có khung.");
            return;
        }

        TMP_Text label = labels[0];
        for (int i = 1; i < labels.Length; i++)
            labels[i].gameObject.SetActive(false);

        label.gameObject.SetActive(true);
        label.text = ShopLabel;
        ChumnUiTheme.StyleText(label, SkinLabelSize, true, UiPalette.Text, true);
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.characterSpacing = 4f;
        label.raycastTarget = false;
        label.alpha = 1f;

        RectTransform rect = label.rectTransform;
        rect.anchorMin = SkinLabelAnchorMin;
        rect.anchorMax = SkinLabelAnchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void CreateSkinButton(Transform canvas, MainMenuManager menu)
    {
        Transform existing = canvas.Find(SkinButtonName);
        Button button;

        if (existing != null)
        {
            button = existing.GetComponent<Button>();
        }
        else
        {
            Transform source = canvas.Find("HowToPlayButton");
            if (source == null)
            {
                Debug.LogWarning("[Chumn Chapter] MainMenu không có HowToPlayButton → không tạo được nút SHOP (nhân bản từ nút này).");
                return;
            }

            GameObject clone = Object.Instantiate(source.gameObject, canvas);
            clone.name = SkinButtonName;
            foreach (TMP_Text label in clone.GetComponentsInChildren<TMP_Text>(true))
                label.text = ShopLabel;

            button = clone.GetComponent<Button>();
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        if (button == null)
            return;

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.gameObject.name == "HOW TO PLAY" || label.gameObject.name == "SKIN")
                label.gameObject.name = ShopLabel;
        }

        Sprite shopArt = EnsureShopButtonSprite();
        Sprite frame = shopArt != null ? shopArt : EnsureBlankButtonSprite();
        Image art = button.GetComponent<Image>();
        if (frame != null && art != null)
            art.sprite = frame;
        StyleShopLabel(button, shopArt == null);

        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, menu.OpenSkins);

        ChumnUiTheme.GetOrAdd<EventTrigger>(button.gameObject);
        ChumnUiTheme.AddFeedback(button, false, true);
        EditorUtility.SetDirty(button);
    }

    private static void LayoutMenuColumn(Transform canvas)
    {
        Transform play = canvas.Find("PlayButton");
        Transform skin = canvas.Find(SkinButtonName);
        if (play == null || skin == null)
        {
            Debug.LogWarning("[Chumn Chapter] Thiếu PlayButton / SkinButton → không xếp cột nút MainMenu.");
            return;
        }

        float x = ((RectTransform)play).anchoredPosition.x;
        for (int i = 0; i < MenuColumnButtons.Length; i++)
        {
            var rt = canvas.Find(MenuColumnButtons[i]) as RectTransform;
            if (rt == null)
                continue;
            rt.anchoredPosition = new Vector2(x, MenuButtonLayout.GetY(MenuColumnButtons[i]));
            EditorUtility.SetDirty(rt);
        }

        skin.SetSiblingIndex(play.GetSiblingIndex() + 1);
    }

    private static void KeepBestWaveBelowPanels(Transform canvas, MainMenuManager menu)
    {
        BestWaveText best = canvas.GetComponentInChildren<BestWaveText>(true);
        if (best == null)
            return;

        int firstPanel = new[] { menu.howToPlayPanel, menu.settingsPanel, menu.chapterSelectPanel, menu.skinPanel, menu.saveSlotPanel, menu.codePanel }
            .Where(p => p != null)
            .Min(p => p.transform.GetSiblingIndex());

        if (best.transform.GetSiblingIndex() > firstPanel)
            best.transform.SetSiblingIndex(firstPanel);

        Transform pill = canvas.Find("BestWavePill");
        if (pill != null)
        {
            pill.SetSiblingIndex(best.transform.GetSiblingIndex());
            while (pill.GetSiblingIndex() > best.transform.GetSiblingIndex())
                pill.SetSiblingIndex(pill.GetSiblingIndex() - 1);
        }
    }

    internal static GameObject FindOrCreatePanel(Transform canvas, string name)
    {
        Transform existing = canvas.Find(name);
        GameObject panel;

        if (existing != null)
        {
            panel = existing.gameObject;
            for (int i = existing.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(existing.GetChild(i).gameObject);
        }
        else
        {
            RectTransform rt = NewRect(name, canvas, Vector2.zero, Vector2.zero);
            panel = rt.gameObject;
        }

        RectTransform root = (RectTransform)panel.transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        return panel;
    }

    internal static Transform BuildFrame(GameObject panel, string backdropName, Vector2 size, out CanvasGroup backdropGroup)
    {
        Image backdrop = NewImage(backdropName, panel.transform, Vector2.zero, Vector2.zero);
        RectTransform b = backdrop.rectTransform;
        b.anchorMin = Vector2.zero;
        b.anchorMax = Vector2.one;
        b.offsetMin = Vector2.zero;
        b.offsetMax = Vector2.zero;
        backdrop.color = UiPalette.Backdrop;
        backdrop.raycastTarget = true;
        backdropGroup = backdrop.gameObject.AddComponent<CanvasGroup>();

        Image frame = NewImage("Panel", panel.transform, size, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "panel");
        frame.pixelsPerUnitMultiplier = FrameBorderScale;
        return frame.transform;
    }

    internal static void WireTransition(GameObject panel, Transform content, CanvasGroup backdrop)
    {
        UiPanelTransition transition = ChumnUiTheme.GetOrAdd<UiPanelTransition>(panel);
        var so = new SerializedObject(transition);
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("backdrop").objectReferenceValue = backdrop;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetArray(SerializedProperty array, Object[] items)
    {
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    internal static Button NewCardButton(string name, Transform parent, Vector2 size, Vector2 position)
    {
        Image image = NewImage(name, parent, size, position);
        ChumnUiTheme.ApplyKit(image, "card");
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ChumnUiTheme.AddFeedback(button, true, true);
        return button;
    }

    internal static Button NewCloseButton(string name, Transform parent, Vector2 position)
    {
        Image image = NewImage(name, parent, CloseSize, position);
        ChumnUiTheme.ApplyKit(image, "btn_close");
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ChumnUiTheme.AddFeedback(button, true, true);
        return button;
    }

    internal static Button NewKitButton(string name, Transform parent, string piece, string label, Vector2 position, Vector2 size)
    {
        Image image = NewImage(name, parent, size, position);
        ChumnUiTheme.ApplyKit(image, piece);
        ChumnUiTheme.FitBorder(image);
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ChumnUiTheme.AddFeedback(button, true, true);

        TMP_Text text = NewText("Label", image.transform, label, Vector2.zero, Vector2.zero, UiPalette.ButtonSize, true, UiPalette.Text);
        RectTransform rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(ButtonLabelInset, 0f);
        rt.offsetMax = new Vector2(-ButtonLabelInset, 0f);
        return button;
    }

    internal static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return rt;
    }

    internal static Image NewImage(string name, Transform parent, Vector2 size, Vector2 position)
    {
        Image image = NewRect(name, parent, size, position).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    internal static TMP_Text NewText(string name, Transform parent, string content, Vector2 size, Vector2 position, float fontSize, bool bold, Color color)
    {
        RectTransform rt = NewRect(name, parent, size, position);
        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        ChumnUiTheme.StyleText(text, fontSize, bold, color, false);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
