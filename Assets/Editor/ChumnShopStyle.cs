using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnShopStyle
{
    private const string BackdropName = "ShopBackdrop";
    private const string FrameName = "PanelFrame";
    private const string FillName = "PanelFill";
    private const string CoinPillName = "CoinPill";
    private const string TabBarName = "TabBar";
    private const string IconTileName = "IconTile";
    private const string IconName = "Icon";
    private const string IconLetterName = "IconLetter";
    private const string PipsName = "LevelPips";
    private const string FlashName = "Flash";
    private const string PriceCoinIconName = "PriceCoinIcon";
    private const string DescriptionName = "DescriptionText";
    private const string PriceTextName = "PriceText";
    private const string PlanetRepairRowName = "PlanetRepairItem";
    private const string RowDividerName = "RowDivider";
    private const string TabUnderlineName = "TabUnderline";
    private const string FlatSpritePath = "Assets/Art/UI/Flat/flat_round.png";

    private const string IconSheetPath = "Assets/Art/UI/shop_icons.png";
    private const string IconFolder = "Assets/Art/UI/ShopIcons";
    private const int IconColumns = 4;
    private const int IconRows = 3;
    private const byte IconAlphaThreshold = 16;
    private const int IconMinComponentSize = 64;
    private const int IconPadding = 4;

    private static readonly string[] IconNames =
    {
        "attack_damage", "attack_speed", "move_speed", "planet_repair",
        "auto_repair", "coin_bonus", "gun", "shield",
        "bomb", "slow_time", "drone", "missile"
    };

    private static readonly Color PriceDisabled = new Color(0.35f, 0.38f, 0.5f, 1f);
    private static readonly Color Pressed = new Color(0.9f, 0.9f, 0.9f, 1f);
    private static readonly Color PriceButtonFill = new Color32(0x5A, 0x44, 0x14, 0xFF);
    private static readonly Color TabUnderlineIdle = new Color32(0x22, 0x3A, 0x50, 0xFF);
    private static readonly Color RowDividerColor = new Color(UiPalette.Neon.r, UiPalette.Neon.g, UiPalette.Neon.b, 0.22f);
    private static readonly Color RowDescriptionColor = new Color32(0xB4, 0xC8, 0xE6, 0xFF);

    private static readonly Vector2 PanelSize = new Vector2(720f, 960f);
    private const float FrameBorderScale = 1.5f;
    private static readonly Vector2 BackdropSize = new Vector2(4000f, 4000f);
    private static readonly Vector2 TitlePosition = new Vector2(-120f, 405f);
    private static readonly Vector2 TitleSize = new Vector2(360f, 60f);
    private const float TitleFontSize = 44f;
    private const float TitleSpacing = 4f;
    private static readonly Vector2 CoinPillPosition = new Vector2(225f, 405f);
    private static readonly Vector2 CoinPillSize = new Vector2(200f, 56f);
    private const float CoinCapPadding = 2f;
    private const float CoinIconSize = 36f;
    private const float CoinTextGap = 12f;
    private const float TabY = 335f;
    private static readonly Vector2 TabSize = new Vector2(206f, 52f);
    private const float TabX = 214f;
    private static readonly Vector2 TabUnderlineSize = new Vector2(TabX, 4f);
    private static readonly float TabUnderlineY = -TabSize.y * 0.5f + 2f;
    private static readonly Vector2 RowSize = new Vector2(640f, 96f);
    private static readonly float[] RowY = { 245f, 139f, 33f, -73f, -179f, -285f };
    private static readonly Vector2 RowDividerSize = new Vector2(RowSize.x - 48f, 2f);
    private const float RowDividerY = -53f;
    private static readonly Vector2 ContinuePosition = new Vector2(0f, -388f);
    private static readonly Vector2 ContinueSize = new Vector2(320f, 72f);
    private const float ContinueLabelPadding = 36f;

    private const float RowTextLeft = -212f;
    private const float RowTextWidth = 356f;
    private static readonly Vector2 IconTilePosition = new Vector2(-266f, 0f);
    private static readonly Vector2 IconTileSize = new Vector2(84f, 84f);
    private static readonly Vector2 IconSize = new Vector2(82f, 82f);
    private const float NameY = 22f;
    private const float DescriptionY = -9f;
    private const float PipsY = -33f;
    private const float LevelTextY = -32f;
    private const float RowNameSize = 30f;
    private const float RowDescriptionSize = 20f;
    private const float RowLevelSize = 18f;
    private const float NameHeight = 40f;
    private const float DescriptionHeight = 26f;
    private const float LevelTextHeight = 24f;
    private const float PipWidth = 24f;
    private const float PipHeight = 8f;
    private static readonly Vector2 PriceButtonPosition = new Vector2(225f, 0f);
    private static readonly Vector2 PriceButtonSize = new Vector2(150f, 60f);
    private static readonly Vector2 PriceCoinPosition = new Vector2(-37f, 0f);
    private static readonly Vector2 PriceCoinSize = new Vector2(24f, 24f);
    private const float FlashInset = 8f;
    private const float AutoSizeMin = 14f;

    private static readonly Dictionary<string, string> ExtraIconFiles = new Dictionary<string, string>
    {
        { "ComboItem", "combo" },
        { "LuckyItem", "lucky" }
    };

    private static readonly Dictionary<string, (int icon, string description)> RowInfo =
        new Dictionary<string, (int, string)>
        {
            { "AttackDamageItem", (0, "Your slash hits harder") },
            { "AttackSpeedItem", (1, "Slash more often") },
            { "MoveSpeedItem", (2, "Run faster") },
            { PlanetRepairRowName, (3, "Restore the ship's HP") },
            { "AutoRepairItem", (4, null) },
            { "CoinBonusItem", (5, null) },
            { "GunItem", (6, "Hold right mouse to shoot") },
            { "ShieldItem", (7, null) },
            { "BombItem", (8, null) },
            { "SlowTimeItem", (9, null) },
            { "DroneItem", (10, null) },
            { "MissileItem", (11, null) },
            { "ComboItem", (-1, null) },
            { "LuckyItem", (-1, null) }
        };

    public static void Apply(ShopTabs tabs)
    {
        RectTransform panel = (RectTransform)tabs.transform;
        Canvas canvas = panel.GetComponentInParent<Canvas>(true);

        var tabsSo = new SerializedObject(tabs);
        GameObject[] upgradeRows = ReadRows(tabsSo.FindProperty("upgradeRows"));
        GameObject[] abilityRows = ReadRows(tabsSo.FindProperty("abilityRows"));
        GameObject[] bonusRows = ReadRows(tabsSo.FindProperty("bonusRows"));
        Button upgradesTab = tabsSo.FindProperty("upgradesTab").objectReferenceValue as Button;
        Button abilitiesTab = tabsSo.FindProperty("abilitiesTab").objectReferenceValue as Button;
        Button bonusTab = tabsSo.FindProperty("bonusTab").objectReferenceValue as Button;

        Sprite coinSprite = FindCoinSprite(canvas.transform);
        if (coinSprite == null)
        {
            Debug.LogWarning("[Chumn Shop Style] Không tìm thấy CoinHUD/CoinIcon → nút giá không có icon coin.");
        }

        Sprite[] icons = LoadIcons(out string iconStatus);
        Sprite priceFrame = LoadPriceFrameSprite();

        foreach (string n in new[] { BackdropName, FrameName, FillName, CoinPillName, TabBarName })
        {
            DestroyChildren(panel, n);
        }

        OrderCanvas(canvas.transform, panel);
        StylePanel(panel);
        StyleHeader(panel, coinSprite);
        StyleTabs(tabsSo, upgradesTab, abilitiesTab, bonusTab);
        StyleContinue(panel.Find("ContinueButton"));
        tabsSo.ApplyModifiedPropertiesWithoutUndo();

        StyleRows(upgradeRows, coinSprite, icons, priceFrame);
        StyleRows(abilityRows, coinSprite, icons, priceFrame);
        StyleRows(bonusRows, coinSprite, icons, priceFrame);

        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.font != ChumnUiTheme.BoldFont && text.font != ChumnUiTheme.RegularFont)
                ChumnUiTheme.StyleText(text, text.fontSize, true, text.color, false);
        }

        Debug.Log("[Chumn Shop Style] ✅ Giao diện Shop: lớp tối, panel, tab, " + (upgradeRows.Length + abilityRows.Length + bonusRows.Length) + " dòng. Icon: " + iconStatus);
    }

    [MenuItem("Tools/Chumn Shop/Restyle Shop")]
    public static void RestyleShop()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Shop Style] Thoát Play Mode rồi chạy lại.");
            return;
        }

        ShopTabs tabs = Object.FindAnyObjectByType<ShopTabs>(FindObjectsInactive.Include);
        if (tabs == null)
        {
            Debug.LogError("[Chumn Shop Style] Không thấy ShopTabs — mở scene Game rồi chạy lại.");
            return;
        }

        Apply(tabs);
        EditorSceneManager.MarkSceneDirty(tabs.gameObject.scene);
        EditorSceneManager.SaveScene(tabs.gameObject.scene);
    }

    public static TMP_Text FindPriceText(Transform row)
    {
        Transform price = row.Find(PriceTextName);
        if (price == null)
        {
            Button button = row.GetComponentInChildren<Button>(true);
            if (button != null) price = button.transform.Find(PriceTextName);
        }

        return price != null ? price.GetComponent<TMP_Text>() : null;
    }

    public static TMP_Text FindButtonLabel(Button button)
    {
        return button.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name != PriceTextName);
    }

    private static void OrderCanvas(Transform canvas, Transform panel)
    {
        Transform chapterCard = canvas.Find("ChapterCard");
        if (chapterCard != null) chapterCard.SetAsLastSibling();
        panel.SetAsLastSibling();

        foreach (string n in new[] { "GameOverPanel", "VictoryPanel", "ChapterCompletePanel", "PausePanel" })
        {
            Transform t = canvas.Find(n);
            if (t != null) t.SetAsLastSibling();
            else if (n != "VictoryPanel" && n != "ChapterCompletePanel") Debug.LogWarning("[Chumn Shop Style] Canvas thiếu " + n + " → không đưa lên trên Shop được.");
        }

        Transform settings = canvas.Find("SettingsPanel");
        if (settings != null) settings.SetAsLastSibling();
    }

    private static void StylePanel(RectTransform panel)
    {
        panel.sizeDelta = PanelSize;

        Image own = panel.GetComponent<Image>();
        if (own != null) own.enabled = false;

        Image backdrop = NewImage(BackdropName, panel, null, UiPalette.ShopBackdrop, BackdropSize, Vector2.zero);
        backdrop.raycastTarget = true;
        backdrop.transform.SetSiblingIndex(0);
        CanvasGroup backdropGroup = backdrop.gameObject.AddComponent<CanvasGroup>();

        Image frame = NewImage(FrameName, panel, null, Color.white, PanelSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "panel");
        frame.pixelsPerUnitMultiplier = FrameBorderScale;
        frame.transform.SetSiblingIndex(1);

        UiPanelTransition transition = ChumnUiTheme.GetOrAdd<UiPanelTransition>(panel.gameObject);
        var so = new SerializedObject(transition);
        so.FindProperty("content").objectReferenceValue = panel;
        so.FindProperty("backdrop").objectReferenceValue = backdropGroup;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleHeader(Transform panel, Sprite coinSprite)
    {
        TMP_Text title = GetText(panel.Find("ShopTitle"));
        if (title != null)
        {
            Place(title.transform, TitlePosition, TitleSize);
            Style(title, TitleFontSize, true, UiPalette.Neon, TextAlignmentOptions.MidlineLeft);
            title.characterSpacing = TitleSpacing;
        }

        TMP_Text coinText = GetText(panel.Find("CoinText"));

        Image pill = NewImage(CoinPillName, panel, null, Color.white, CoinPillSize, CoinPillPosition);
        pill.enabled = false;

        float cap = CoinPillSize.y * 0.5f;
        float iconLeft = -CoinPillSize.x * 0.5f + cap + CoinCapPadding;
        float textLeft = iconLeft + CoinIconSize + CoinTextGap;
        float textRight = CoinPillSize.x * 0.5f - cap;

        Image icon = null;
        if (coinSprite != null)
        {
            icon = NewImage("CoinIcon", pill.transform, coinSprite, Color.white, Vector2.one * CoinIconSize, new Vector2(iconLeft + CoinIconSize * 0.5f, 0f));
            icon.preserveAspect = true;
        }

        if (coinText != null)
        {
            pill.transform.SetSiblingIndex(coinText.transform.GetSiblingIndex());

            Place(coinText.transform,
                new Vector2(CoinPillPosition.x + (textLeft + textRight) * 0.5f, CoinPillPosition.y),
                new Vector2(textRight - textLeft, 50f));
            Style(coinText, UiPalette.BodySize, true, UiPalette.Gold, TextAlignmentOptions.Center);

            if (icon != null)
                pill.gameObject.AddComponent<ShopCoinHeaderLayout>().Configure(icon.rectTransform, coinText, CoinTextGap);
        }
    }

    private static void StyleTabs(SerializedObject tabsSo, Button upgradesTab, Button abilitiesTab, Button bonusTab)
    {
        StyleTab(upgradesTab, -TabX, tabsSo.FindProperty("upgradesLabel"));
        StyleTab(abilitiesTab, 0f, tabsSo.FindProperty("abilitiesLabel"));
        StyleTab(bonusTab, TabX, tabsSo.FindProperty("bonusLabel"));

        tabsSo.FindProperty("activeColor").colorValue = UiPalette.Neon;
        tabsSo.FindProperty("inactiveColor").colorValue = TabUnderlineIdle;
        tabsSo.FindProperty("activeLabelColor").colorValue = UiPalette.Text;
        tabsSo.FindProperty("inactiveLabelColor").colorValue = UiPalette.TextMuted;
    }

    private static void StyleTab(Button tab, float x, SerializedProperty labelProperty)
    {
        if (tab == null)
            return;

        Place(tab.transform, new Vector2(x, TabY), TabSize);

        DestroyChildren(tab.transform, TabUnderlineName);
        Image hitArea = tab.GetComponent<Image>();
        if (hitArea != null)
        {
            hitArea.sprite = null;
            hitArea.type = Image.Type.Simple;
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;
            EditorUtility.SetDirty(hitArea);
        }

        Image underline = NewImage(TabUnderlineName, tab.transform, null, TabUnderlineIdle, TabUnderlineSize, new Vector2(0f, TabUnderlineY));
        underline.transform.SetSiblingIndex(0);
        tab.targetGraphic = underline;
        tab.transition = Selectable.Transition.ColorTint;
        tab.colors = Colors(Color.white, Color.white, Pressed, Color.white);
        EditorUtility.SetDirty(tab);
        ChumnUiTheme.AddFeedback(tab, true, false);

        TMP_Text label = FindButtonLabel(tab);
        if (label != null)
        {
            Style(label, UiPalette.BodySize, true, UiPalette.Text, TextAlignmentOptions.Center, 18f);
            label.characterSpacing = 2f;
        }

        labelProperty.objectReferenceValue = label;
    }

    private static void StyleContinue(Transform continueButton)
    {
        if (continueButton == null)
        {
            Debug.LogWarning("[Chumn Shop Style] Không tìm thấy ContinueButton.");
            return;
        }

        Place(continueButton, ContinuePosition, ContinueSize);
        Button button = continueButton.GetComponent<Button>();
        StyleKitButton(button, "btn_green", Colors(Color.white, Color.white, Pressed, Color.white));
        ChumnUiTheme.AddFeedback(button, true, true);

        TMP_Text label = FindButtonLabel(button);
        if (label != null)
        {
            Style(label, UiPalette.ButtonSize, true, UiPalette.Text, TextAlignmentOptions.Center, 20f);
            label.text = "CONTINUE";
            label.characterSpacing = 2f;
            label.rectTransform.offsetMin = new Vector2(ContinueLabelPadding, label.rectTransform.offsetMin.y);
            label.rectTransform.offsetMax = new Vector2(-ContinueLabelPadding, label.rectTransform.offsetMax.y);
        }
    }

    private static void StyleRows(GameObject[] rows, Sprite coinSprite, Sprite[] icons, Sprite flat)
    {
        int count = Mathf.Min(rows.Length, RowY.Length);
        for (int i = 0; i < count; i++)
            StyleRow(rows[i], RowY[i], coinSprite, icons, flat, i < count - 1);
    }

    private static void StyleRow(GameObject row, float y, Sprite coinSprite, Sprite[] icons, Sprite flat, bool hasDivider)
    {
        if (row == null)
            return;

        Transform rt = row.transform;
        foreach (string n in new[] { IconTileName, PipsName, FlashName, RowDividerName })
        {
            DestroyChildren(rt, n);
        }

        bool hasInfo = RowInfo.TryGetValue(row.name, out var info);
        if (!hasInfo)
        {
            Debug.LogWarning("[Chumn Shop Style] Dòng lạ '" + row.name + "' → không có icon.");
            info = (-1, null);
        }

        RectTransform rect = (RectTransform)rt;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = RowSize;
        rect.anchoredPosition = new Vector2(0f, y);
        rect.localScale = Vector3.one;

        Image background = row.GetComponent<Image>();
        if (background != null)
        {
            background.enabled = false;
            EditorUtility.SetDirty(background);
        }

        Outline outline = row.GetComponent<Outline>();
        if (outline != null) Object.DestroyImmediate(outline);

        if (hasDivider)
            NewImage(RowDividerName, rt, null, RowDividerColor, RowDividerSize, new Vector2(0f, RowDividerY));

        TMP_Text nameText = GetText(rt.Find("NameText"));
        RectTransform tile = NewRect(IconTileName, rt);
        tile.sizeDelta = IconTileSize;
        tile.anchoredPosition = IconTilePosition;

        Sprite icon = icons != null && info.icon >= 0 && info.icon < icons.Length ? icons[info.icon] : null;
        if (icon == null && ExtraIconFiles.TryGetValue(row.name, out string extra))
            icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/icon_" + extra + ".png");
        if (icon != null)
        {
            Image iconImage = NewImage(IconName, tile.transform, icon, Color.white, IconSize, Vector2.zero);
            iconImage.preserveAspect = true;
        }
        else
        {
            string letter = nameText != null && nameText.text.Length > 0 ? nameText.text.Substring(0, 1) : "?";
            TMP_Text placeholder = NewText(IconLetterName, tile.transform, letter, IconTileSize, Vector2.zero);
            Style(placeholder, UiPalette.BodySize, true, UiPalette.Text, TextAlignmentOptions.Center);
        }

        float textCenter = RowTextLeft + RowTextWidth * 0.5f;
        if (nameText != null)
        {
            Place(nameText.transform, new Vector2(textCenter, NameY), new Vector2(RowTextWidth, NameHeight));
            Style(nameText, RowNameSize, true, UiPalette.Text, TextAlignmentOptions.MidlineLeft, AutoSizeMin);
        }

        TMP_Text description = GetText(rt.Find(DescriptionName));
        if (description == null && nameText != null)
        {
            GameObject copy = Object.Instantiate(nameText.gameObject, rt);
            copy.name = DescriptionName;
            description = copy.GetComponent<TMP_Text>();
        }

        if (description != null)
        {
            if (info.description != null) description.text = info.description;
            Place(description.transform, new Vector2(textCenter, DescriptionY), new Vector2(RowTextWidth, DescriptionHeight));
            Style(description, RowDescriptionSize, false, RowDescriptionColor, TextAlignmentOptions.MidlineLeft, AutoSizeMin);
        }

        LevelPips pips = CreatePips(rt);

        bool isRepair = row.name == PlanetRepairRowName;
        TMP_Text levelText = GetText(rt.Find("LevelText"));
        if (levelText == null && isRepair)
            levelText = NewText("LevelText", rt, "", Vector2.zero, Vector2.zero);

        if (levelText != null)
        {
            levelText.gameObject.SetActive(isRepair);
            if (isRepair)
            {
                Place(levelText.transform, new Vector2(RowTextLeft + 100f, LevelTextY), new Vector2(200f, LevelTextHeight));
                Style(levelText, RowLevelSize, true, UiPalette.Neon, TextAlignmentOptions.MidlineLeft, AutoSizeMin);
            }
        }

        Button button = row.GetComponentInChildren<Button>(true);
        GameObject coinIcon = null;
        if (button != null)
        {
            DestroyChildren(button.transform, PriceCoinIconName);
            Place(button.transform, PriceButtonPosition, PriceButtonSize);

            if (button.targetGraphic is Image fill)
            {
                fill.sprite = flat;
                fill.type = flat != null ? Image.Type.Sliced : Image.Type.Simple;
                fill.pixelsPerUnitMultiplier = 1f;
                fill.color = flat != null ? Color.white : PriceButtonFill;
                EditorUtility.SetDirty(fill);
            }

            button.transition = Selectable.Transition.ColorTint;
            button.colors = Colors(Color.white, Color.white, Pressed, PriceDisabled);
            ChumnUiTheme.AddFeedback(button, true, false);

            TMP_Text price = FindPriceText(rt);
            if (price != null)
            {
                price.transform.SetParent(button.transform, false);
                Place(price.transform, ShopRowStyle.PricePosition, ShopRowStyle.PriceSize);
                Color priceColor = price.color;
                Style(price, UiPalette.BodySize, true, priceColor, TextAlignmentOptions.Center, AutoSizeMin);
            }

            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label != price) label.gameObject.SetActive(false);
            }

            if (coinSprite != null)
            {
                Image coin = NewImage(PriceCoinIconName, button.transform, coinSprite, Color.white, ShopRowStyle.PriceCoinSize, PriceCoinPosition);
                coin.preserveAspect = true;
                coinIcon = coin.gameObject;
            }
        }

        Image flash = NewImage(FlashName, rt, null, new Color(1f, 1f, 1f, 0f), RowSize - Vector2.one * (FlashInset * 2f), Vector2.zero);
        flash.transform.SetAsLastSibling();

        ShopRowPunch punch = row.GetComponent<ShopRowPunch>();
        if (punch == null) punch = row.AddComponent<ShopRowPunch>();
        var punchSo = new SerializedObject(punch);
        punchSo.FindProperty("button").objectReferenceValue = button;
        punchSo.FindProperty("flash").objectReferenceValue = flash;
        punchSo.ApplyModifiedPropertiesWithoutUndo();

        Component rowUi = row.GetComponent<ShopUpgradeUI>();
        if (rowUi == null) rowUi = row.GetComponent<ShopItemUI>();
        if (rowUi != null)
        {
            var uiSo = new SerializedObject(rowUi);
            uiSo.FindProperty("levelPips").objectReferenceValue = pips;
            uiSo.FindProperty("priceCoinIcon").objectReferenceValue = coinIcon;
            if (isRepair) uiSo.FindProperty("levelText").objectReferenceValue = levelText;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static LevelPips CreatePips(Transform row)
    {
        RectTransform container = NewRect(PipsName, row);
        container.pivot = new Vector2(0f, 0.5f);
        container.sizeDelta = new Vector2(LevelPips.MaxPips * 32f - 6f, PipHeight);
        container.anchoredPosition = new Vector2(RowTextLeft, PipsY);

        var images = new Image[LevelPips.MaxPips];
        for (int i = 0; i < images.Length; i++)
        {
            RectTransform pip = NewRect("Pip" + i, container);
            pip.anchorMin = pip.anchorMax = pip.pivot = new Vector2(0f, 0.5f);
            pip.sizeDelta = new Vector2(PipWidth, PipHeight);
            pip.anchoredPosition = new Vector2(i * 32f, 0f);
            images[i] = pip.gameObject.AddComponent<Image>();
            images[i].raycastTarget = false;
        }

        LevelPips pips = container.gameObject.AddComponent<LevelPips>();
        var so = new SerializedObject(pips);
        SerializedProperty array = so.FindProperty("pips");
        array.arraySize = images.Length;
        for (int i = 0; i < images.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
        so.FindProperty("filledColor").colorValue = UiPalette.Neon;
        so.ApplyModifiedPropertiesWithoutUndo();

        pips.Show(0, 0);
        container.gameObject.SetActive(true);
        return pips;
    }

    private static Sprite[] LoadIcons(out string status)
    {
        if (!File.Exists(IconSheetPath))
        {
            status = "chưa có " + IconSheetPath + " → ô icon hiện chữ cái tạm.";
            return null;
        }

        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!sheet.LoadImage(File.ReadAllBytes(IconSheetPath)))
            {
                status = "không đọc được " + IconSheetPath + " → chữ cái tạm.";
                Debug.LogWarning("[Chumn Shop Style] " + status);
                return null;
            }

            Color32[] pixels = sheet.GetPixels32();
            if (!IconSheetSlicer.HasTransparency(pixels, IconAlphaThreshold))
            {
                status = "ảnh không có nền trong suốt (tạo lại bằng ChatGPT, yêu cầu transparent background) → chữ cái tạm.";
                Debug.LogWarning("[Chumn Shop Style] " + status);
                return null;
            }

            RectInt[] rects = IconSheetSlicer.SliceGrid(pixels, sheet.width, sheet.height, IconColumns, IconRows, IconAlphaThreshold, IconMinComponentSize);
            int found = rects.Count(r => r.width > 0);
            if (found != IconNames.Length)
            {
                status = "chỉ thấy " + found + "/" + IconNames.Length + " icon theo lưới 4 × 3 (icon lệch ô hoặc chạm nhau) → chữ cái tạm.";
                Debug.LogWarning("[Chumn Shop Style] " + status);
                return null;
            }

            Directory.CreateDirectory(IconFolder);
            var paths = new string[rects.Length];
            for (int i = 0; i < rects.Length; i++)
            {
                RectInt r = Pad(rects[i], IconPadding, sheet.width, sheet.height);
                var crop = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false);
                crop.SetPixels(sheet.GetPixels(r.x, r.y, r.width, r.height));
                crop.Apply();
                paths[i] = IconFolder + "/icon_" + IconNames[i] + ".png";
                File.WriteAllBytes(paths[i], crop.EncodeToPNG());
                Object.DestroyImmediate(crop);
            }

            var sprites = new Sprite[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                AssetDatabase.ImportAsset(paths[i], ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(paths[i]);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
            }

            status = "đã cắt " + sprites.Length + " icon vào " + IconFolder + ".";
            return sprites;
        }
        finally
        {
            Object.DestroyImmediate(sheet);
        }
    }

    private static Sprite LoadFlatSprite()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(FlatSpritePath);
        if (existing != null)
            return existing;

        Texture2D tex = UiFallbackSprites.CreateFrame(64, 64, 0, 14, Color.white, Color.white);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FlatSpritePath));
            File.WriteAllBytes(FlatSpritePath, tex.EncodeToPNG());
            ChumnUiTheme.ImportSprite(FlatSpritePath, new Vector4(16f, 16f, 16f, 16f));
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }

        Sprite created = AssetDatabase.LoadAssetAtPath<Sprite>(FlatSpritePath);
        if (created == null)
            Debug.LogWarning("[Chumn Shop Style] Không tạo được " + FlatSpritePath + " → nút giá thành ô vuông phẳng.");
        return created;
    }

    private static readonly Color PriceFrameBorder = new Color32(0xD9, 0xA2, 0x4A, 0xFF);
    private static readonly Color PriceFrameFill = ShopRowStyle.PriceFrameFill;
    private const string PriceFrameSpritePath = "Assets/Art/UI/Flat/price_frame.png";

    private static Sprite LoadPriceFrameSprite()
    {
        Texture2D tex = UiFallbackSprites.CreateFrame(64, 48, 3, 14, PriceFrameBorder, PriceFrameFill);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PriceFrameSpritePath));
            File.WriteAllBytes(PriceFrameSpritePath, tex.EncodeToPNG());
            ChumnUiTheme.ImportSprite(PriceFrameSpritePath, new Vector4(16f, 16f, 16f, 16f));
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PriceFrameSpritePath);
        if (sprite == null)
            Debug.LogWarning("[Chumn Shop Style] Không tạo được " + PriceFrameSpritePath + " → nút giá dùng ô phẳng cũ.");
        return sprite;
    }

    private static RectInt Pad(RectInt r, int padding, int width, int height)
    {
        int xMin = Mathf.Max(0, r.xMin - padding);
        int yMin = Mathf.Max(0, r.yMin - padding);
        int xMax = Mathf.Min(width, r.xMax + padding);
        int yMax = Mathf.Min(height, r.yMax + padding);
        return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
    }

    private static GameObject[] ReadRows(SerializedProperty array)
    {
        var rows = new GameObject[array.arraySize];
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = array.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
        }

        return rows;
    }

    private static Sprite FindCoinSprite(Transform canvas)
    {
        Transform icon = canvas.Find("CoinHUD/CoinIcon");
        Image image = icon != null ? icon.GetComponent<Image>() : null;
        return image != null ? image.sprite : null;
    }

    private static void DestroyChildren(Transform parent, string childName)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName) Object.DestroyImmediate(child.gameObject);
        }
    }

    private static TMP_Text GetText(Transform t)
    {
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    private static void Style(TMP_Text text, float size, bool bold, Color color, TextAlignmentOptions alignment, float autoSizeMin = 0f)
    {
        ChumnUiTheme.StyleText(text, size, bold, color, false);
        text.enableAutoSizing = autoSizeMin > 0f;
        if (autoSizeMin > 0f)
        {
            text.fontSizeMin = autoSizeMin;
            text.fontSizeMax = size;
        }

        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.characterSpacing = 0f;
        text.raycastTarget = false;
    }

    private static void StyleKitButton(Button button, string piece, ColorBlock colors)
    {
        if (button == null)
            return;

        if (button.targetGraphic is Image image)
        {
            ChumnUiTheme.ApplyKit(image, piece);
            ChumnUiTheme.FitBorder(image);
        }

        button.transition = Selectable.Transition.ColorTint;
        button.colors = colors;
    }

    private static ColorBlock Colors(Color normal, Color highlighted, Color pressed, Color disabled)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = normal;
        colors.disabledColor = disabled;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        return colors;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 position)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, string text, Vector2 size, Vector2 position)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        return tmp;
    }

    private static void Place(Transform t, Vector2 position, Vector2 size)
    {
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
