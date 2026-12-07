using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class ChumnOverlayStyle
{
    private const float FrameBorderScale = 1.5f;
    private const float ButtonLabelInset = 36f;

    private static readonly Vector2 ButtonSize = new Vector2(360f, 80f);

    private static readonly Vector2 PausePanelSize = new Vector2(640f, 600f);
    private static readonly Vector2 PauseTitlePosition = new Vector2(0f, 190f);
    private static readonly Vector2 PauseTitleSize = new Vector2(560f, 80f);
    private static readonly Vector2 PauseStatsPosition = new Vector2(0f, 115f);
    private static readonly Vector2 PauseStatsSize = new Vector2(560f, 44f);
    private const float PauseStatsSpacing = 10f;
    private const float PauseCoinIconSize = 32f;
    private static readonly Vector2 ResumePosition = new Vector2(0f, 25f);
    private static readonly Vector2 PauseSettingsPosition = new Vector2(0f, -75f);
    private static readonly Vector2 PauseQuitPosition = new Vector2(0f, -175f);

    private static readonly Vector2 GameOverTitlePosition = new Vector2(0f, 270f);
    private static readonly Vector2 GameOverTitleSize = new Vector2(1100f, 140f);
    private static readonly Vector2 StatsCardPosition = new Vector2(0f, 30f);
    private static readonly Vector2 StatsCardSize = new Vector2(520f, 280f);
    private static readonly Vector2 WaveLabelPosition = new Vector2(0f, 86f);
    private static readonly Vector2 WaveNumberPosition = new Vector2(0f, 2f);
    private static readonly Vector2 WaveNumberSize = new Vector2(440f, 128f);
    private static readonly Vector2 BestTextPosition = new Vector2(0f, -84f);
    private static readonly Vector2 StatsLineSize = new Vector2(440f, 44f);
    private static readonly Vector2 RecordBadgePosition = new Vector2(0f, -160f);
    private static readonly Vector2 RecordBadgeSize = new Vector2(360f, 64f);
    private static readonly Vector2 RecordLabelSize = new Vector2(300f, 44f);
    private static readonly Vector2 SparkleSize = new Vector2(16f, 16f);
    private static readonly Vector2[] SparklePositions =
    {
        new Vector2(-206f, 26f), new Vector2(206f, 26f), new Vector2(-226f, -18f), new Vector2(226f, -18f)
    };
    private static readonly Vector2 RestartPosition = new Vector2(-200f, -400f);
    private static readonly Vector2 GameOverQuitPosition = new Vector2(200f, -400f);
    private static readonly Vector2 ReviveAdPosition = new Vector2(-235f, -295f);
    private static readonly Vector2 ReviveStarPosition = new Vector2(235f, -295f);
    private static readonly Vector2 ReviveButtonSize = new Vector2(450f, 80f);
    private const string ReviveLabelPlaceholder = "-";

    private const string VictoryPanelName = "VictoryPanel";
    private static readonly Vector2 VictoryTitlePosition = new Vector2(0f, 300f);
    private static readonly Vector2 VictorySubtitleOffset = new Vector2(0f, -95f);
    private static readonly Vector2 VictorySubtitleSize = new Vector2(1100f, 44f);
    private static readonly Vector2 VictoryButtonSize = new Vector2(440f, 80f);
    private static readonly Vector2 KeepPlayingPosition = new Vector2(-240f, -300f);
    private static readonly Vector2 VictoryQuitPosition = new Vector2(240f, -300f);

    public const string SettingsPrefabPath = "Assets/Prefabs/UI/SettingsPanel.prefab";
    private const string SettingsPanelName = "SettingsPanel";
    private static readonly Vector2 SettingsPanelSize = new Vector2(1100f, 980f);
    private static readonly Vector2 SettingsTitlePosition = new Vector2(0f, 400f);
    private static readonly Vector2 SettingsTitleSize = new Vector2(620f, 80f);
    private static readonly Vector2 SettingsClosePosition = new Vector2(-84f, -84f);
    private static readonly Vector2 SettingsCloseSize = new Vector2(72f, 72f);
    private static readonly Vector2 SectionDividerSize = new Vector2(960f, 16f);
    private const float SectionDividerGap = 32f;
    private const float SectionHeaderX = -340f;
    private static readonly Vector2 SectionHeaderSize = new Vector2(280f, 44f);
    private const float RowLabelX = -340f;
    private static readonly Vector2 RowLabelSize = new Vector2(280f, 44f);
    private const float SliderX = 70f;
    private static readonly Vector2 SliderSize = new Vector2(520f, 40f);
    private static readonly Vector2 HandleSize = new Vector2(28f, 4f);
    private const float PercentX = 420f;
    private static readonly Vector2 PercentSize = new Vector2(110f, 44f);
    private const float OnButtonX = -120f;
    private const float OffButtonX = 30f;
    private static readonly Vector2 ChoiceButtonSize = new Vector2(140f, 60f);
    private const float ChoiceLabelInset = 20f;
    private const float AudioHeaderY = 335f;
    private const float MasterRowY = 260f;
    private const float SfxRowY = 205f;
    private const float BgmRowY = 150f;
    private const float DisplayHeaderY = 90f;
    private const float FullscreenRowY = 10f;
    private const float ResolutionRowY = -65f;
    private const float GameplayHeaderY = -130f;
    private const float ShakeRowY = -215f;
    private const float LanguageHeaderY = -280f;
    private const float LanguageRowY = -365f;
    private static readonly Vector2 ResolutionArrowSize = new Vector2(96f, 60f);
    private const float ResolutionPrevX = -142f;
    private const float ResolutionValueX = 40f;
    private static readonly Vector2 ResolutionValueSize = new Vector2(250f, 60f);
    private const float ResolutionNextX = 222f;
    private static readonly Vector2 LanguageButtonSize = new Vector2(240f, 60f);
    private const float LanguageVietnameseX = -360f;
    private const float LanguageEnglishX = -100f;
    private static readonly Color TrackColor = new Color32(0x0F, 0x13, 0x28, 0xFF);

    [MenuItem("Tools/Chumn UI/Style Pause + Game Over")]
    private static void StyleMenu()
    {
        ChumnUiTheme.ResetWarnings();
        RunGame();
    }

    public static bool RunGame()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        GameManager gameManager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        PauseManager pauseManager = gameManager != null ? gameManager.GetComponent<PauseManager>() : null;
        if (gameManager == null || gameManager.gameOverPanel == null || pauseManager == null)
        {
            Debug.LogError("[Chumn UI] Không tìm thấy GameManager / GameOverPanel / PauseManager. Mở scene Game rồi chạy lại.");
            return false;
        }

        var pauseSo = new SerializedObject(pauseManager);
        GameObject pausePanel = pauseSo.FindProperty("pausePanel").objectReferenceValue as GameObject;
        if (pausePanel == null)
        {
            Debug.LogError("[Chumn UI] PauseManager chưa có PausePanel. Chạy Tools > Chumn UI > Setup Pause + High Score trước.");
            return false;
        }

        GameObject gameOverPanel = gameManager.gameOverPanel;
        Sprite coinSprite = FindCoinSprite(gameOverPanel.transform.parent);

        StylePause(pausePanel, pauseSo, pauseManager, gameManager, coinSprite);
        StyleGameOver(gameOverPanel, gameManager);

        VictoryScreen victory = ChumnUiTheme.GetOrAdd<VictoryScreen>(gameManager.gameObject);
        GameObject victoryPanel = FindOrCreatePanel(gameOverPanel.transform.parent, VictoryPanelName);
        StyleVictory(victoryPanel, victory, gameManager);

        ChapterCompleteScreen complete = ChumnUiTheme.GetOrAdd<ChapterCompleteScreen>(gameManager.gameObject);
        GameObject completePanel = FindOrCreatePanel(gameOverPanel.transform.parent, "ChapterCompletePanel");
        StyleComplete(completePanel, complete, gameManager);

        FreeSpinScreen freeSpin = ChumnUiTheme.GetOrAdd<FreeSpinScreen>(gameManager.gameObject);
        GameObject freeSpinPanel = FindOrCreatePanel(gameOverPanel.transform.parent, FreeSpinPanelName);
        StyleFreeSpin(freeSpinPanel, freeSpin);

        gameOverPanel.transform.SetAsLastSibling();
        victoryPanel.transform.SetAsLastSibling();
        completePanel.transform.SetAsLastSibling();
        freeSpinPanel.transform.SetAsLastSibling();
        pausePanel.transform.SetAsLastSibling();

        SettingsMenu settings = PlaceSettings(gameOverPanel.transform.parent, BuildSettingsPrefab());
        pauseSo.FindProperty("settingsMenu").objectReferenceValue = settings;
        pauseSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(gameOverPanel.scene);
        EditorSceneManager.SaveScene(gameOverPanel.scene);

        Debug.Log("[Chumn UI] ✅ Xong! Pause + Game Over + màn thắng đã khoác UI kit. Scene đã lưu.");
        return true;
    }

    private const string FreeSpinPanelName = "FreeSpinPanel";
    private static readonly Vector2 FreeSpinFrameSize = new Vector2(1300f, 560f);
    private static readonly Vector2 FreeSpinTitlePosition = new Vector2(0f, 220f);
    private static readonly Vector2 FreeSpinViewportSize = new Vector2(1180f, 250f);
    private static readonly Vector2 FreeSpinViewportPosition = new Vector2(0f, 30f);
    private static readonly Vector2 SpinCardSize = new Vector2(200f, 230f);
    private const float SpinCardStep = 220f;
    private static readonly Vector2 SpinIconSize = new Vector2(120f, 120f);
    private static readonly Vector2 SpinIconPosition = new Vector2(0f, 25f);
    private static readonly Vector2 SpinNameSize = new Vector2(190f, 44f);
    private static readonly Vector2 SpinNamePosition = new Vector2(0f, -72f);
    private const float SpinNameFontSize = 22f;
    private static readonly Vector2 SpinMarkerSize = new Vector2(26f, 26f);
    private static readonly Vector2 SpinRaysSize = new Vector2(560f, 560f);
    private static readonly Vector2 SpinRareSize = new Vector2(220f, 48f);
    private static readonly Vector2 SpinRarePosition = new Vector2(170f, 168f);
    private const float SpinRareFontSize = 30f;
    private static readonly Vector2 FreeSpinResultPosition = new Vector2(0f, -135f);
    private static readonly Vector2 FreeSpinResultSize = new Vector2(1000f, 64f);
    private static readonly Vector2 FreeSpinContinuePosition = new Vector2(0f, -215f);
    private const string ShopIconFolder = "Assets/Art/UI/ShopIcons/";

    private static void StyleFreeSpin(GameObject panel, FreeSpinScreen screen)
    {
        ClearPanel(panel);

        Image backdrop = NewBackdrop("FreeSpinBackdrop", panel.transform, UiPalette.Backdrop);
        backdrop.gameObject.AddComponent<FreeSpinSkipArea>().Configure(screen);

        Image frame = NewImage("Panel", panel.transform, FreeSpinFrameSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "panel");
        frame.pixelsPerUnitMultiplier = FrameBorderScale;
        frame.raycastTarget = true;
        frame.gameObject.AddComponent<FreeSpinSkipArea>().Configure(screen);
        Transform p = frame.transform;

        NewText("Title", p, "FREE SPIN", PauseTitleSize, FreeSpinTitlePosition, UiPalette.TitleSize, true, UiPalette.Neon).characterSpacing = 2f;

        Image rays = NewImage("Rays", p, SpinRaysSize, FreeSpinViewportPosition);
        rays.color = new Color(1f, 1f, 1f, 0f);

        RectTransform viewport = NewRect("Viewport", p, FreeSpinViewportSize, FreeSpinViewportPosition);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform strip = NewRect("Strip", viewport, Vector2.zero, Vector2.zero);

        RectTransform template = NewRect("SpinCardTemplate", strip, SpinCardSize, Vector2.zero);
        Image border = NewImage("Border", template, SpinCardSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(border, "card");
        Image icon = NewImage("Icon", template, SpinIconSize, SpinIconPosition);
        icon.preserveAspect = true;
        NewText("Name", template, "-",
             SpinNameSize, SpinNamePosition, SpinNameFontSize, true, UiPalette.Text);
        template.gameObject.SetActive(false);

        float markerEdge = FreeSpinViewportSize.y * 0.5f + SpinMarkerSize.y * 0.15f;
        Image markerTop = NewImage("MarkerTop", p, SpinMarkerSize, FreeSpinViewportPosition + new Vector2(0f, markerEdge));
        Image markerBottom = NewImage("MarkerBottom", p, SpinMarkerSize, FreeSpinViewportPosition - new Vector2(0f, markerEdge));
        foreach (Image marker in new[] { markerTop, markerBottom })
        {
            marker.color = UiPalette.Gold;
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        RectTransform confetti = NewRect("Confetti", p, Vector2.zero, FreeSpinViewportPosition);

        TMP_Text rare = NewText("Rare", p, "RARE!", SpinRareSize, SpinRarePosition, SpinRareFontSize, true, new Color(0.85f, 0.6f, 1f));
        rare.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -10f);
        rare.gameObject.SetActive(false);

        TMP_Text result = NewText("Result", p, "+1 SHIELD (Q)", FreeSpinResultSize, FreeSpinResultPosition, UiPalette.TitleSize * 0.75f, true, UiPalette.Gold);
        result.text = "";

        Button next = NewKitButton("SpinContinueButton", p, "btn_green", "CONTINUE", FreeSpinContinuePosition, screen.Close);

        Image flash = NewImage("Flash", p, FreeSpinFrameSize, Vector2.zero);
        flash.color = new Color(1f, 1f, 1f, 0f);

        int count = System.Enum.GetValues(typeof(ShopItemId)).Length;
        var icons = new Sprite[count];
        foreach (ShopItemId id in System.Enum.GetValues(typeof(ShopItemId)))
            icons[(int)id] = AssetDatabase.LoadAssetAtPath<Sprite>(ShopIconFolder + IconFile(id));

        screen.Configure(panel, strip, template.gameObject, result, next, flash, icons, SpinCardStep);
        screen.ConfigureFeel(frame.rectTransform, viewport, markerTop.rectTransform, markerBottom.rectTransform, rays, confetti, rare);
        EditorUtility.SetDirty(screen);
        panel.SetActive(false);
    }

    private static string IconFile(ShopItemId id)
    {
        switch (id)
        {
            case ShopItemId.Shield: return "icon_shield.png";
            case ShopItemId.AutoRepair: return "icon_auto_repair.png";
            case ShopItemId.CoinBonus: return "icon_coin_bonus.png";
            case ShopItemId.Bomb: return "icon_bomb.png";
            case ShopItemId.SlowTime: return "icon_slow_time.png";
            case ShopItemId.Drone: return "icon_drone.png";
            case ShopItemId.Missile: return "icon_missile.png";
            case ShopItemId.Combo: return "icon_combo.png";
            case ShopItemId.Lucky: return "icon_lucky.png";
            default: return "";
        }
    }

    private static void StylePause(GameObject pausePanel, SerializedObject pauseSo, PauseManager pauseManager, GameManager gameManager, Sprite coinSprite)
    {
        GameOverSequence copiedSequence = pausePanel.GetComponent<GameOverSequence>();
        if (copiedSequence != null) Object.DestroyImmediate(copiedSequence);

        ClearPanel(pausePanel);

        Image backdrop = NewBackdrop("PauseBackdrop", pausePanel.transform, UiPalette.Backdrop);

        Image frame = NewImage("Panel", pausePanel.transform, PausePanelSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "panel");
        frame.pixelsPerUnitMultiplier = FrameBorderScale;
        Transform panel = frame.transform;

        TMP_Text title = NewText("PauseText", panel, "PAUSED", PauseTitleSize, PauseTitlePosition, UiPalette.TitleSize, true, UiPalette.Neon);
        title.characterSpacing = 2f;

        RectTransform stats = NewRect("PauseStats", panel, PauseStatsSize, PauseStatsPosition);
        HorizontalLayoutGroup row = stats.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = PauseStatsSpacing;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        TMP_Text waveLabel = NewText("WaveLabel", stats, PauseManager.FormatWave(1), PauseStatsSize, Vector2.zero, UiPalette.BodySize, false, UiPalette.TextMuted);

        Image coinIcon = NewImage("CoinIcon", stats, new Vector2(PauseCoinIconSize, PauseCoinIconSize), Vector2.zero);
        coinIcon.sprite = coinSprite;
        coinIcon.preserveAspect = true;
        LayoutElement iconLayout = coinIcon.gameObject.AddComponent<LayoutElement>();
        iconLayout.minWidth = iconLayout.preferredWidth = PauseCoinIconSize;
        iconLayout.minHeight = iconLayout.preferredHeight = PauseCoinIconSize;

        TMP_Text coinLabel = NewText("CoinLabel", stats, "0", PauseStatsSize, Vector2.zero, UiPalette.BodySize, false, UiPalette.TextMuted);

        NewKitButton("ResumeButton", panel, "btn_cyan", "RESUME", ResumePosition, pauseManager.Resume);
        NewKitButton("SettingsButton", panel, "btn_dark", "SETTINGS", PauseSettingsPosition, pauseManager.OpenSettings);
        NewKitButton("QuitButton", panel, "btn_dark", "MAIN MENU", PauseQuitPosition, gameManager.QuitToMainMenu);

        UiPanelTransition transition = ChumnUiTheme.GetOrAdd<UiPanelTransition>(pausePanel);
        var transitionSo = new SerializedObject(transition);
        transitionSo.FindProperty("content").objectReferenceValue = panel;
        transitionSo.FindProperty("backdrop").objectReferenceValue = backdrop.GetComponent<CanvasGroup>();
        transitionSo.ApplyModifiedPropertiesWithoutUndo();

        pauseSo.FindProperty("waveLabel").objectReferenceValue = waveLabel;
        pauseSo.FindProperty("coinLabel").objectReferenceValue = coinLabel;
        pauseSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleGameOver(GameObject gameOverPanel, GameManager gameManager)
    {
        ClearPanel(gameOverPanel);
        Transform root = gameOverPanel.transform;

        Image backdrop = NewBackdrop("GameOverBackdrop", root, Color.black);

        TMP_Text title = NewText("GameOverText", root, "GAME OVER", GameOverTitleSize, GameOverTitlePosition, UiPalette.DisplaySize, true, UiPalette.Danger);

        ResultStats stats = BuildResultStats(root);

        RectTransform buttons = NewRect("Buttons", root, Vector2.zero, Vector2.zero);
        CanvasGroup buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();

        NewKitButton("RestartButton", buttons, "btn_cyan", "RESTART", RestartPosition, gameManager.RestartGame);
        NewKitButton("QuitButton", buttons, "btn_dark", "MAIN MENU", GameOverQuitPosition, gameManager.QuitToMainMenu);

        ReviveUI revive = ChumnUiTheme.GetOrAdd<ReviveUI>(gameOverPanel);
        Button adButton = NewKitButton("ReviveAdButton", buttons, "btn_gold", ReviveLabelPlaceholder, ReviveAdPosition, ReviveButtonSize, revive.WatchAd);
        Button starButton = NewKitButton("ReviveStarButton", buttons, "btn_green", ReviveLabelPlaceholder, ReviveStarPosition, ReviveButtonSize, revive.ReviveWithStar);
        TMP_Text adLabel = adButton.GetComponentInChildren<TMP_Text>(true);
        TMP_Text starLabel = starButton.GetComponentInChildren<TMP_Text>(true);
        adLabel.fontSize = UiPalette.BodySize;
        starLabel.fontSize = UiPalette.BodySize;

        var reviveSo = new SerializedObject(revive);
        reviveSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        reviveSo.FindProperty("adButton").objectReferenceValue = adButton;
        reviveSo.FindProperty("adLabel").objectReferenceValue = adLabel;
        reviveSo.FindProperty("starButton").objectReferenceValue = starButton;
        reviveSo.FindProperty("starLabel").objectReferenceValue = starLabel;
        reviveSo.ApplyModifiedPropertiesWithoutUndo();

        WireSequence(gameOverPanel, backdrop, title, stats, buttonsGroup);
    }

    private static GameObject FindOrCreatePanel(Transform canvas, string name)
    {
        Transform existing = canvas.Find(name);
        if (existing != null)
            return existing.gameObject;

        RectTransform rt = NewRect(name, canvas, Vector2.zero, Vector2.zero);
        Stretch(rt, Vector2.zero);
        return rt.gameObject;
    }

    private static void StyleVictory(GameObject victoryPanel, VictoryScreen victory, GameManager gameManager)
    {
        ClearPanel(victoryPanel);
        Transform root = victoryPanel.transform;

        Image backdrop = NewBackdrop("VictoryBackdrop", root, Color.black);

        TMP_Text title = NewText("VictoryText", root, "THEY MADE IT!", GameOverTitleSize, VictoryTitlePosition, UiPalette.DisplaySize, true, UiPalette.Gold);
        TMP_Text subtitle = NewText("VictorySubtitle", title.transform, "The evacuation ship is safe", VictorySubtitleSize, VictorySubtitleOffset, UiPalette.BodySize, false, UiPalette.Text);

        ResultStats stats = BuildResultStats(root);

        RectTransform buttons = NewRect("Buttons", root, Vector2.zero, Vector2.zero);
        CanvasGroup buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();

        NewKitButton("KeepPlayingButton", buttons, "btn_cyan", "KEEP PLAYING", KeepPlayingPosition, VictoryButtonSize, victory.KeepPlaying);
        NewKitButton("QuitButton", buttons, "btn_dark", "MAIN MENU", VictoryQuitPosition, VictoryButtonSize, victory.QuitToMainMenu);

        WireSequence(victoryPanel, backdrop, title, stats, buttonsGroup);

        var so = new SerializedObject(victory);
        so.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("subtitleText").objectReferenceValue = subtitle;
        so.FindProperty("gameManager").objectReferenceValue = gameManager;
        so.ApplyModifiedPropertiesWithoutUndo();

        victoryPanel.SetActive(false);
    }

    private static void StyleComplete(GameObject completePanel, ChapterCompleteScreen complete, GameManager gameManager)
    {
        ClearPanel(completePanel);
        Transform root = completePanel.transform;

        Image backdrop = NewBackdrop("CompleteBackdrop", root, Color.black);

        TMP_Text title = NewText("CompleteText", root, "CHAPTER 1 COMPLETE", GameOverTitleSize, VictoryTitlePosition, UiPalette.DisplaySize * 0.75f, true, UiPalette.Neon);
        TMP_Text subtitle = NewText("CompleteSubtitle", title.transform, "+100 STAR", VictorySubtitleSize, VictorySubtitleOffset, UiPalette.BodySize, true, UiPalette.Gold);

        ResultStats stats = BuildResultStats(root);

        RectTransform buttons = NewRect("Buttons", root, Vector2.zero, Vector2.zero);
        CanvasGroup buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();

        NewKitButton("NextChapterButton", buttons, "btn_cyan", "NEXT CHAPTER", KeepPlayingPosition, VictoryButtonSize, complete.NextChapter);
        NewKitButton("QuitButton", buttons, "btn_dark", "MAIN MENU", VictoryQuitPosition, VictoryButtonSize, complete.QuitToMainMenu);

        WireSequence(completePanel, backdrop, title, stats, buttonsGroup);

        var so = new SerializedObject(complete);
        so.FindProperty("completePanel").objectReferenceValue = completePanel;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("subtitleText").objectReferenceValue = subtitle;
        so.FindProperty("gameManager").objectReferenceValue = gameManager;
        so.ApplyModifiedPropertiesWithoutUndo();

        completePanel.SetActive(false);
    }

    private struct ResultStats
    {
        public CanvasGroup Card;
        public TMP_Text WaveNumber;
        public TMP_Text BestText;
        public RectTransform Badge;
        public RectTransform[] Sparkles;
    }

    private static ResultStats BuildResultStats(Transform root)
    {
        Image card = NewImage("StatsCard", root, StatsCardSize, StatsCardPosition);
        ChumnUiTheme.ApplyKit(card, "card");
        CanvasGroup cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        cardGroup.interactable = false;
        cardGroup.blocksRaycasts = false;

        NewText("WaveLabel", card.transform, "WAVE", StatsLineSize, WaveLabelPosition, UiPalette.BodySize, true, UiPalette.TextMuted);
        TMP_Text waveNumber = NewText("WaveNumber", card.transform, "0", WaveNumberSize, WaveNumberPosition, UiPalette.DisplaySize, true, UiPalette.Text);
        TMP_Text bestText = NewText("BestText", card.transform, GameOverSequence.FormatBest(0), StatsLineSize, BestTextPosition, UiPalette.BodySize, false, UiPalette.TextMuted);

        Image badge = NewImage("RecordBadge", root, RecordBadgeSize, RecordBadgePosition);
        ChumnUiTheme.ApplyKit(badge, "pill");
        ChumnUiTheme.FitBorder(badge);
        NewText("RecordLabel", badge.transform, "NEW RECORD!", RecordLabelSize, Vector2.zero, UiPalette.BodySize, true, UiPalette.Gold);

        var sparkles = new RectTransform[SparklePositions.Length];
        for (int i = 0; i < sparkles.Length; i++)
        {
            Image sparkle = NewImage("Sparkle", badge.transform, SparkleSize, SparklePositions[i]);
            sparkle.color = UiPalette.Gold;
            sparkle.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            sparkles[i] = sparkle.rectTransform;
        }

        badge.gameObject.SetActive(false);

        return new ResultStats
        {
            Card = cardGroup,
            WaveNumber = waveNumber,
            BestText = bestText,
            Badge = badge.rectTransform,
            Sparkles = sparkles,
        };
    }

    private static void WireSequence(GameObject panel, Image backdrop, TMP_Text title, ResultStats stats, CanvasGroup buttonsGroup)
    {
        GameOverSequence sequence = ChumnUiTheme.GetOrAdd<GameOverSequence>(panel);
        var so = new SerializedObject(sequence);
        so.FindProperty("backdrop").objectReferenceValue = backdrop.GetComponent<CanvasGroup>();
        so.FindProperty("title").objectReferenceValue = title.rectTransform;
        so.FindProperty("statsCard").objectReferenceValue = stats.Card;
        so.FindProperty("waveNumber").objectReferenceValue = stats.WaveNumber;
        so.FindProperty("bestText").objectReferenceValue = stats.BestText;
        so.FindProperty("recordBadge").objectReferenceValue = stats.Badge;
        so.FindProperty("buttons").objectReferenceValue = buttonsGroup;

        SerializedProperty sparkleArray = so.FindProperty("sparkles");
        sparkleArray.arraySize = stats.Sparkles.Length;
        for (int i = 0; i < stats.Sparkles.Length; i++)
            sparkleArray.GetArrayElementAtIndex(i).objectReferenceValue = stats.Sparkles[i];

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static GameObject BuildSettingsPrefab()
    {
        ChumnUiTheme.EnsureFolder("Assets/Prefabs/UI");

        var root = new GameObject(SettingsPanelName, typeof(RectTransform));
        var rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image backdrop = NewBackdrop("SettingsBackdrop", root.transform, UiPalette.Backdrop);

        Image frame = NewImage("Panel", root.transform, SettingsPanelSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "panel");
        frame.pixelsPerUnitMultiplier = FrameBorderScale;
        Transform panel = frame.transform;

        NewText("SettingsTitle", panel, "SETTINGS", SettingsTitleSize, SettingsTitlePosition, UiPalette.TitleSize, true, UiPalette.Neon).characterSpacing = 2f;

        Image close = NewImage("CloseButton", panel, SettingsCloseSize, Vector2.zero);
        close.rectTransform.anchorMin = Vector2.one;
        close.rectTransform.anchorMax = Vector2.one;
        close.rectTransform.anchoredPosition = SettingsClosePosition;
        ChumnUiTheme.ApplyKit(close, "btn_close");
        Button closeButton = MakeButton(close);

        NewSectionHeader("AudioHeader", panel, "AUDIO", AudioHeaderY);
        Slider master = NewVolumeRow("Master", "Master Volume", "MasterVolumeSlider", panel, MasterRowY, out TMP_Text masterValue);
        Slider sfx = NewVolumeRow("SFX", "SFX Volume", "SFXVolumeSlider", panel, SfxRowY, out TMP_Text sfxValue);
        Slider bgm = NewVolumeRow("BGM", "BGM Volume", "BGMVolumeSlider", panel, BgmRowY, out TMP_Text bgmValue);

        NewSectionHeader("DisplayHeader", panel, "DISPLAY", DisplayHeaderY);
        NewChoiceRow("Fullscreen", "Fullscreen", panel, FullscreenRowY, out Button fullscreenOn, out Button fullscreenOff);
        NewRowLabel("ResolutionLabel", panel, "Resolution", ResolutionRowY);
        Button resolutionPrev = NewChoiceButton("ResolutionPrevButton", panel, "<", new Vector2(ResolutionPrevX, ResolutionRowY), ResolutionArrowSize);
        TMP_Text resolutionValue = NewText("ResolutionValue", panel, "1920 × 1080", ResolutionValueSize, new Vector2(ResolutionValueX, ResolutionRowY), UiPalette.BodySize, true, UiPalette.Text);
        Button resolutionNext = NewChoiceButton("ResolutionNextButton", panel, ">", new Vector2(ResolutionNextX, ResolutionRowY), ResolutionArrowSize);

        NewSectionHeader("GameplayHeader", panel, "GAMEPLAY", GameplayHeaderY);
        NewChoiceRow("Shake", "Camera Shake", panel, ShakeRowY, out Button shakeOn, out Button shakeOff);

        NewSectionHeader("LanguageHeader", panel, "LANGUAGE", LanguageHeaderY);
        Button languageVietnamese = NewChoiceButton("LanguageVietnameseButton", panel, "TIẾNG VIỆT", new Vector2(LanguageVietnameseX, LanguageRowY), LanguageButtonSize);
        Button languageEnglish = NewChoiceButton("LanguageEnglishButton", panel, "ENGLISH", new Vector2(LanguageEnglishX, LanguageRowY), LanguageButtonSize);

        UiPanelTransition transition = root.AddComponent<UiPanelTransition>();
        var transitionSo = new SerializedObject(transition);
        transitionSo.FindProperty("content").objectReferenceValue = panel;
        transitionSo.FindProperty("backdrop").objectReferenceValue = backdrop.GetComponent<CanvasGroup>();
        transitionSo.ApplyModifiedPropertiesWithoutUndo();

        SettingsMenu menu = root.AddComponent<SettingsMenu>();
        var so = new SerializedObject(menu);
        so.FindProperty("fullscreenOn").objectReferenceValue = fullscreenOn;
        so.FindProperty("fullscreenOff").objectReferenceValue = fullscreenOff;
        so.FindProperty("shakeOn").objectReferenceValue = shakeOn;
        so.FindProperty("shakeOff").objectReferenceValue = shakeOff;
        so.FindProperty("closeButton").objectReferenceValue = closeButton;
        so.FindProperty("languageVietnamese").objectReferenceValue = languageVietnamese;
        so.FindProperty("languageEnglish").objectReferenceValue = languageEnglish;
        so.FindProperty("resolutionPrev").objectReferenceValue = resolutionPrev;
        so.FindProperty("resolutionNext").objectReferenceValue = resolutionNext;
        so.FindProperty("resolutionValue").objectReferenceValue = resolutionValue;
        so.FindProperty("master").objectReferenceValue = master;
        so.FindProperty("sfx").objectReferenceValue = sfx;
        so.FindProperty("bgm").objectReferenceValue = bgm;
        so.FindProperty("masterValue").objectReferenceValue = masterValue;
        so.FindProperty("sfxValue").objectReferenceValue = sfxValue;
        so.FindProperty("bgmValue").objectReferenceValue = bgmValue;
        so.FindProperty("selectedSprite").objectReferenceValue = ChumnUiTheme.Kit("btn_cyan");
        so.FindProperty("unselectedSprite").objectReferenceValue = ChumnUiTheme.Kit("btn_dark");
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static SettingsMenu PlaceSettings(Transform canvas, GameObject prefab)
    {
        Transform old = canvas.Find(SettingsPanelName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
        instance.SetActive(false);
        instance.transform.SetAsLastSibling();
        return instance.GetComponent<SettingsMenu>();
    }

    private static void NewSectionHeader(string name, Transform panel, string label, float y)
    {
        TMP_Text header = NewText(name, panel, label, SectionHeaderSize, new Vector2(SectionHeaderX, y), UiPalette.BodySize, true, UiPalette.Neon);
        header.alignment = TextAlignmentOptions.MidlineLeft;

        Image divider = NewImage(name + "Divider", panel, SectionDividerSize, new Vector2(0f, y - SectionDividerGap));
        ChumnUiTheme.ApplyKit(divider, "divider");
        ChumnUiTheme.FitBorder(divider);
    }

    private static TMP_Text NewRowLabel(string name, Transform panel, string label, float y)
    {
        TMP_Text text = NewText(name, panel, label, RowLabelSize, new Vector2(RowLabelX, y), UiPalette.BodySize, false, UiPalette.Text);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        return text;
    }

    private static Slider NewVolumeRow(string key, string label, string sliderName, Transform panel, float y, out TMP_Text value)
    {
        NewRowLabel(key + "Label", panel, label, y);
        value = NewText(key + "Value", panel, "100%", PercentSize, new Vector2(PercentX, y), UiPalette.BodySize, true, UiPalette.Text);

        RectTransform root = NewRect(sliderName, panel, SliderSize, new Vector2(SliderX, y));

        Image frame = NewImage("Frame", root, Vector2.zero, Vector2.zero);
        Stretch(frame.rectTransform, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "bar");
        ChumnUiTheme.FitBorder(frame);
        Vector2 inset = UiKitSpec.GetBarInset(frame.sprite.rect.height, frame.pixelsPerUnitMultiplier);

        Image track = NewImage("Track", root, Vector2.zero, Vector2.zero);
        Stretch(track.rectTransform, inset);
        track.color = TrackColor;
        track.raycastTarget = true;
        track.transform.SetSiblingIndex(0);

        RectTransform fillArea = NewRect("Fill Area", root, Vector2.zero, Vector2.zero);
        Stretch(fillArea, inset);
        fillArea.SetSiblingIndex(1);

        Image fill = NewImage("Fill", fillArea, Vector2.zero, Vector2.zero);
        Stretch(fill.rectTransform, Vector2.zero);
        fill.color = UiPalette.Neon;

        RectTransform handleArea = NewRect("Handle Slide Area", root, Vector2.zero, Vector2.zero);
        Stretch(handleArea, new Vector2(inset.x, 0f));

        Image handle = NewImage("Handle", handleArea, HandleSize, Vector2.zero);
        handle.color = UiPalette.Text;
        handle.raycastTarget = true;

        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        return slider;
    }

    private static void NewChoiceRow(string key, string label, Transform panel, float y, out Button on, out Button off)
    {
        NewRowLabel(key + "Label", panel, label, y);
        on = NewChoiceButton(key + "OnButton", panel, "ON", new Vector2(OnButtonX, y));
        off = NewChoiceButton(key + "OffButton", panel, "OFF", new Vector2(OffButtonX, y));
    }

    private static Button NewChoiceButton(string name, Transform panel, string label, Vector2 position)
    {
        return NewChoiceButton(name, panel, label, position, ChoiceButtonSize);
    }

    private static Button NewChoiceButton(string name, Transform panel, string label, Vector2 position, Vector2 size)
    {
        Image image = NewImage(name, panel, size, position);
        ChumnUiTheme.ApplyKit(image, "btn_dark");
        ChumnUiTheme.FitBorder(image);
        Button button = MakeButton(image);

        TMP_Text text = NewText("Label", image.transform, label, Vector2.zero, Vector2.zero, UiPalette.BodySize, true, UiPalette.Text);
        Stretch(text.rectTransform, new Vector2(ChoiceLabelInset, 0f));
        return button;
    }

    private static Button MakeButton(Image image)
    {
        image.raycastTarget = true;

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ChumnUiTheme.AddFeedback(button, true, true);
        return button;
    }

    private static void Stretch(RectTransform rt, Vector2 inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = inset;
        rt.offsetMax = -inset;
    }

    private static void ClearPanel(GameObject panel)
    {
        Transform t = panel.transform;
        for (int i = t.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(t.GetChild(i).gameObject);

        Image own = panel.GetComponent<Image>();
        if (own != null)
        {
            own.enabled = false;
            EditorUtility.SetDirty(own);
        }
    }

    private static Sprite FindCoinSprite(Transform canvas)
    {
        Transform icon = canvas.Find("CoinHUD/CoinIcon");
        Image image = icon != null ? icon.GetComponent<Image>() : null;
        if (image != null)
            return image.sprite;

        ChumnUiTheme.WarnOnce("pause-coin", "Không thấy CoinHUD/CoinIcon → icon coin trên bảng Pause để trống (chạy Tools > Chumn UI > Style HUD rồi chạy lại).");
        return null;
    }

    private static Image NewBackdrop(string name, Transform parent, Color color)
    {
        Image image = NewImage(name, parent, Vector2.zero, Vector2.zero);
        RectTransform rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        image.color = color;
        image.raycastTarget = true;
        image.gameObject.AddComponent<CanvasGroup>();
        return image;
    }

    private static Button NewKitButton(string name, Transform parent, string piece, string label, Vector2 position, UnityAction onClick)
    {
        return NewKitButton(name, parent, piece, label, position, ButtonSize, onClick);
    }

    private static Button NewKitButton(string name, Transform parent, string piece, string label, Vector2 position, Vector2 size, UnityAction onClick)
    {
        Image image = NewImage(name, parent, size, position);
        ChumnUiTheme.ApplyKit(image, piece);
        ChumnUiTheme.FitBorder(image);

        Button button = MakeButton(image);
        UnityEventTools.AddPersistentListener(button.onClick, onClick);

        TMP_Text text = NewText("Label", image.transform, label, Vector2.zero, Vector2.zero, UiPalette.ButtonSize, true, UiPalette.Text);
        RectTransform rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(ButtonLabelInset, 0f);
        rt.offsetMax = new Vector2(-ButtonLabelInset, 0f);

        return button;
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return rt;
    }

    private static Image NewImage(string name, Transform parent, Vector2 size, Vector2 position)
    {
        RectTransform rt = NewRect(name, parent, size, position);
        Image image = rt.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, string content, Vector2 size, Vector2 position, float fontSize, bool bold, Color color)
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
