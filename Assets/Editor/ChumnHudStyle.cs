using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnHudStyle
{
    private const string ShipSpritePath = "Assets/Art/Ship/SpaceShip.png";
    private const string MeteorSheetPath = "Assets/Art/Meteors/MenuGame.png";
    private const string MeteorSpriteName = "MenuGame_14";
    private const string ShieldIconPath = "Assets/Art/UI/ShopIcons/icon_shield.png";
    private const string BombIconPath = "Assets/Art/UI/ShopIcons/icon_bomb.png";
    private const string SlowTimeIconPath = "Assets/Art/UI/ShopIcons/icon_slow_time.png";
    private const string GunIconPath = "Assets/Art/UI/ShopIcons/icon_gun.png";
    private const string VignettePath = "Assets/Art/UI/Kit/Generated/vignette.png";

    private static readonly Color TrackColor = Hex(0x0F, 0x13, 0x28);
    private static readonly Color SkillBackplateColor = new Color(0x08 / 255f, 0x0C / 255f, 0x1E / 255f, 0.92f);
    private const float SkillBackplateSize = 72f;
    private static readonly Color TrailColor = new Color(1f, 1f, 1f, 0.85f);
    private static readonly Color BossFillColor = Hex(0xFF, 0x33, 0x66);
    private static readonly Color BandColor = new Color(0f, 0f, 0f, 0.55f);

    private static readonly Vector2 ShipBarSize = new Vector2(360f, 44f);
    private static readonly Vector2 BossBarSize = new Vector2(600f, 30f);

    private static readonly Vector2 PauseButtonPosition = new Vector2(-76f, -100f);
    private static readonly Vector2 PauseButtonSize = new Vector2(72f, 72f);
    private static readonly Vector2 CoinPillPosition = new Vector2(-238f, -100f);
    private static readonly Vector2 CoinPillSize = new Vector2(220f, 56f);

    private const float CoinCapPadding = 2f;
    private const float CoinIconSize = 36f;
    private const float CoinTextGap = 6f;

    private const float SkillGap = 22f;
    private const float SkillSlotSize = 88f;
    private const float SkillKeyFontSize = 28f;
    private static readonly Vector2 SkillKeyBadgeSize = new Vector2(38f, 38f);
    private static readonly Vector2 SkillKeyBadgeOffset = new Vector2(6f, 6f);
    private static readonly Vector2 SkillKeyOutline = new Vector2(2f, -2f);

    private static readonly Vector2 MeteorIconSize = new Vector2(32f, 32f);
    private static readonly Vector2 MeteorTextSize = new Vector2(110f, 38f);
    private const float MeteorRowGap = 6f;

    private static readonly string[] HudGroups =
        { "HPBackground", "SkillBar", "AmmoHUD", "WaveHUD", "ChapterProgress", "CoinHUD", "BossHPBackground", "WaveAnnouncement", "WaveBanner" };

    private static Vector2 Reference => ChumnUiTheme.ReferenceResolution;

    [MenuItem("Tools/Chumn UI/Style HUD")]
    private static void StyleHudMenu()
    {
        ChumnUiTheme.ResetWarnings();
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn HUD] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        PlanetHealthUI hpUi = Object.FindFirstObjectByType<PlanetHealthUI>(FindObjectsInactive.Include);
        if (hpUi == null)
        {
            Debug.LogError("[Chumn HUD] Không tìm thấy PlanetHealthUI (Canvas). Mở scene Game rồi chạy lại.");
            return false;
        }

        RectTransform canvas = (RectTransform)hpUi.transform;
        ChumnUiTheme.MatchHeight(canvas.GetComponent<Canvas>());

        StyleShipBar(canvas, hpUi);
        StyleBossBar(canvas);
        StyleWaveHud(canvas);
        StyleCoin(canvas);
        StyleCombo(canvas);
        StyleChapterProgress(canvas);
        StyleDoubler(canvas);
        CreatePauseButton(canvas);
        StyleSkillBar(canvas);
        StyleAmmo(canvas);
        StyleWaveAnnouncement(canvas);
        DisableHudRaycasts(canvas);
        CreateLowHealthVignette(canvas);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);

        Debug.Log("[Chumn HUD] ✅ Xong! HUD neon: thanh máu, bảng Wave, ô coin + nút Pause, ô Q dưới thanh máu, chữ WAVE, chữ combo + ô x2 Coin. Scene đã lưu.");
        return true;
    }

    private static void AlignWithCoinRow(RectTransform bar, RectTransform canvas)
    {
        Rect rect = UiLayoutMath.GetRectInCanvas(bar, canvas, Reference);
        float targetCenterY = Reference.y + CoinPillPosition.y;
        bar.anchoredPosition += new Vector2(0f, targetCenterY - rect.center.y);
        EditorUtility.SetDirty(bar);
    }

    private static void StyleShipBar(RectTransform canvas, PlanetHealthUI hpUi)
    {
        RectTransform bar = canvas.Find("HPBackground") as RectTransform;
        Image fill = FindImage(bar, "HPFill");
        TMP_Text text = FindText(bar, "HPText");
        if (bar == null || fill == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu HPBackground / HPFill trên Canvas.");
            return;
        }

        foreach (string n in new[] { "HPTrack", "HPTrail", "HPFrame", "ShipIcon" }) DestroyChildren(bar, n);

        HealthBarTrail trail = StyleBar(bar, fill, text, "HP", ShipBarSize, Color.white, fill.color, out Image frame);
        AlignWithCoinRow(bar, canvas);

        Sprite ship = LoadLargestSprite(ShipSpritePath);
        if (ship != null)
        {
            Image icon = NewImage("ShipIcon", bar, ship, Color.white);
            Anchor(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(64f, 22f));
            icon.preserveAspect = true;
        }
        else
        {
            Debug.LogWarning("[Chumn HUD] Không tìm thấy sprite máy bay trong " + ShipSpritePath + " → không có icon.");
        }

        var so = new SerializedObject(hpUi);
        so.FindProperty("damageTrail").objectReferenceValue = trail;
        so.FindProperty("frame").objectReferenceValue = frame;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleBossBar(RectTransform canvas)
    {
        BossHealthUI bossUi = canvas.GetComponent<BossHealthUI>();
        RectTransform bar = canvas.Find("BossHPBackground") as RectTransform;
        if (bossUi == null || bar == null)
        {
            Debug.LogWarning("[Chumn HUD] Chưa có thanh Boss → chạy Tools > Chumn Boss > Setup Boss rồi chạy lại tool này.");
            return;
        }

        Image fill = FindImage(bar, "BossHPFill");
        TMP_Text hpText = FindText(bar, "BossHPText");
        if (fill == null || hpText == null)
        {
            Debug.LogError("[Chumn HUD] Thanh Boss thiếu BossHPFill / BossHPText.");
            return;
        }

        foreach (string n in new[] { "BossHPTrack", "BossHPTrail", "BossHPFrame", "BossIcon", "BossName", "HPTrack", "HPTrail", "HPFrame", "ShipIcon" })
        {
            DestroyChildren(bar, n);
        }

        bar.localScale = Vector3.one;
        HealthBarTrail trail = StyleBar(bar, fill, null, "BossHP", BossBarSize, UiPalette.Danger, BossFillColor, out _);

        Anchor(hpText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 4f), new Vector2(200f, 32f));
        StyleHudText(hpText, UiPalette.CaptionSize, true, UiPalette.Text, TextAlignmentOptions.BottomRight);
        hpText.text = "15 / 15";

        TMP_Text nameText = NewText("BossName", bar, "BOSS");
        Anchor(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(200f, 32f));
        StyleHudText(nameText, UiPalette.CaptionSize, true, UiPalette.Danger, TextAlignmentOptions.BottomLeft);
        nameText.characterSpacing = 4f;

        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>(FindObjectsInactive.Include);
        SpriteRenderer bossRenderer = spawner != null && spawner.BossMeteorPrefab != null
            ? spawner.BossMeteorPrefab.GetComponentInChildren<SpriteRenderer>(true)
            : null;
        if (bossRenderer != null && bossRenderer.sprite != null)
        {
            Image icon = NewImage("BossIcon", bar, bossRenderer.sprite, Color.white);
            Anchor(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 6f), new Vector2(64f, 64f));
            icon.preserveAspect = true;
        }
        else
        {
            Debug.LogWarning("[Chumn HUD] Không lấy được sprite Boss (MeteorSpawner > Boss Meteor Prefab) → không có icon.");
        }

        var so = new SerializedObject(bossUi);
        so.FindProperty("damageTrail").objectReferenceValue = trail;
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static HealthBarTrail StyleBar(RectTransform bar, Image fill, TMP_Text text, string prefix, Vector2 size,
        Color frameTint, Color fillColor, out Image frame)
    {
        bar.sizeDelta = size;

        Image own = bar.GetComponent<Image>();
        if (own != null)
        {
            own.sprite = null;
            own.color = Color.clear;
            own.raycastTarget = false;
            own.enabled = false;
        }

        frame = NewImage(prefix + "Frame", bar, null, frameTint);
        ChumnUiTheme.ApplyKit(frame, "bar", frameTint);
        Inset(frame.rectTransform, 0f);
        ChumnUiTheme.FitBorder(frame);
        Vector2 inset = UiKitSpec.GetBarInset(frame.sprite.rect.height, frame.pixelsPerUnitMultiplier);

        Image track = NewImage(prefix + "Track", bar, null, TrackColor);
        Inset(track.rectTransform, inset);
        track.transform.SetSiblingIndex(0);

        Image trailImage = NewImage(prefix + "Trail", bar, fill.sprite, TrailColor);
        SetHorizontalFill(trailImage);
        Inset(trailImage.rectTransform, inset);
        trailImage.transform.SetSiblingIndex(1);

        SetHorizontalFill(fill);
        fill.color = fillColor;
        Inset(fill.rectTransform, inset);
        fill.transform.SetSiblingIndex(2);

        frame.transform.SetSiblingIndex(3);

        if (text != null)
        {
            Inset(text.rectTransform, 0f);
            StyleHudText(text, 24f, true, UiPalette.Text, TextAlignmentOptions.Center);
            text.transform.SetAsLastSibling();
        }

        HealthBarTrail trail = ChumnUiTheme.GetOrAdd<HealthBarTrail>(bar.gameObject);
        var so = new SerializedObject(trail);
        so.FindProperty("trail").objectReferenceValue = trailImage;
        so.ApplyModifiedPropertiesWithoutUndo();
        return trail;
    }

    private static readonly Vector2 WaveHudSize = new Vector2(300f, 130f);
    private const float WaveHudGap = 12f;
    private const float WaveTitleFontSize = 40f;
    private const float WaveTitleY = 41f;
    private const float MeteorRowY = -5f;
    private const float ComboRowY = -47f;
    private static readonly Vector2 WaveColumnTextSize = new Vector2(300f, 52f);
    private static readonly Vector2 ComboColumnSize = new Vector2(300f, 38f);

    private static void StyleWaveHud(RectTransform canvas)
    {
        RectTransform hud = canvas.Find("WaveHUD") as RectTransform;
        TMP_Text waveText = FindText(hud, "WaveText");
        TMP_Text meteorText = FindText(hud, "MeteorText");
        if (hud == null || waveText == null || meteorText == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu WaveHUD / WaveText / MeteorText trên Canvas.");
            return;
        }

        DestroyChildren(hud, "MeteorIcon");

        float top = CoinPillPosition.y - CoinPillSize.y * 0.5f - WaveHudGap;
        Anchor(hud, new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(CoinPillPosition.x, top), WaveHudSize);

        Anchor(waveText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, WaveTitleY), WaveColumnTextSize);
        StyleHudText(waveText, WaveTitleFontSize, true, UiPalette.Text, TextAlignmentOptions.Center);

        float rowLeft = -(MeteorIconSize.x + MeteorRowGap + MeteorTextSize.x) * 0.5f;

        Sprite meteor = AssetDatabase.LoadAllAssetsAtPath(MeteorSheetPath).OfType<Sprite>().FirstOrDefault(s => s.name == MeteorSpriteName);
        if (meteor != null)
        {
            Image icon = NewImage("MeteorIcon", hud, meteor, Color.white);
            icon.preserveAspect = true;
            Anchor(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rowLeft + MeteorIconSize.x * 0.5f, MeteorRowY), MeteorIconSize);
        }
        else
        {
            Debug.LogWarning("[Chumn HUD] Không tìm thấy sprite " + MeteorSpriteName + " trong " + MeteorSheetPath + " → bộ đếm meteor không có icon.");
        }

        Anchor(meteorText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(rowLeft + MeteorIconSize.x + MeteorRowGap + MeteorTextSize.x * 0.5f, MeteorRowY), MeteorTextSize);
        StyleHudText(meteorText, UiPalette.BodySize, false, UiPalette.Text, TextAlignmentOptions.MidlineLeft);
        meteorText.overflowMode = TextOverflowModes.Overflow;
    }

    private static void StyleCoin(RectTransform canvas)
    {
        RectTransform coin = canvas.Find("CoinHUD") as RectTransform;
        CoinManager coinManager = Object.FindFirstObjectByType<CoinManager>(FindObjectsInactive.Include);
        if (coin == null || coinManager == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu CoinHUD / CoinManager.");
            return;
        }

        foreach (string n in new[] { "CoinPill", "CoinValue" }) DestroyChildren(coin, n);
        Anchor(coin, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), CoinPillPosition, CoinPillSize);

        foreach (TMP_Text old in coin.GetComponentsInChildren<TMP_Text>(true))
        {
            StyleHudText(old, UiPalette.BodySize, true, UiPalette.Text, TextAlignmentOptions.MidlineRight);
            old.text = "";
            old.enabled = false;
        }

        Image pill = NewImage("CoinPill", coin, null, Color.white);
        ChumnUiTheme.ApplyKit(pill, "pill");
        Inset(pill.rectTransform, 0f);
        ChumnUiTheme.FitBorder(pill);
        pill.transform.SetSiblingIndex(0);

        float cap = CoinPillSize.y * 0.5f;
        float iconLeft = -CoinPillSize.x * 0.5f + cap + CoinCapPadding;
        float valueLeft = iconLeft + CoinIconSize + CoinTextGap;
        float valueRight = CoinPillSize.x * 0.5f - cap;

        RectTransform icon = coin.Find("CoinIcon") as RectTransform;
        if (icon != null)
        {
            Anchor(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(iconLeft + CoinIconSize * 0.5f, 0f), Vector2.one * CoinIconSize);
            icon.SetSiblingIndex(1);
        }

        TMP_Text value = NewText("CoinValue", coin, "0");
        Anchor(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2((valueLeft + valueRight) * 0.5f, 0f), new Vector2(valueRight - valueLeft, 50f));
        StyleHudText(value, UiPalette.BodySize, true, UiPalette.Text, TextAlignmentOptions.Midline);
        value.enableAutoSizing = true;
        value.fontSizeMin = 18f;
        value.fontSizeMax = UiPalette.BodySize;

        CoinHudDisplay display = ChumnUiTheme.GetOrAdd<CoinHudDisplay>(coin.gameObject);
        var displaySo = new SerializedObject(display);
        displaySo.FindProperty("label").objectReferenceValue = value;
        displaySo.FindProperty("bumpTarget").objectReferenceValue = value.rectTransform;
        displaySo.FindProperty("coinIcon").objectReferenceValue = icon;
        displaySo.ApplyModifiedPropertiesWithoutUndo();

        var managerSo = new SerializedObject(coinManager);
        managerSo.FindProperty("gameplayCoinText").objectReferenceValue = null;
        managerSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePauseButton(RectTransform canvas)
    {
        DestroyChildren(canvas, "PauseButton");

        PauseManager pauseManager = Object.FindFirstObjectByType<PauseManager>(FindObjectsInactive.Include);
        if (pauseManager == null)
        {
            Debug.LogWarning("[Chumn HUD] Chưa có PauseManager (Tools > Chumn UI > Setup Pause + High Score) → không tạo nút Pause.");
            return;
        }

        Image image = NewImage("PauseButton", canvas, null, Color.white);
        ChumnUiTheme.ApplyKit(image, "btn_pause");
        image.raycastTarget = true;
        Anchor(image.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), PauseButtonPosition, PauseButtonSize);

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        UnityEventTools.AddPersistentListener(button.onClick, pauseManager.Pause);
        ChumnUiTheme.AddFeedback(button, true, true);

        Transform before = canvas.Find("ChapterCard");
        if (before == null) before = canvas.Find("ShopPanel");
        if (before != null)
            image.transform.SetSiblingIndex(before.GetSiblingIndex());
    }

    private static void StyleSkillBar(RectTransform canvas)
    {
        (string key, string iconPath)[] slots =
        {
            ("Q", ShieldIconPath),
            ("E", BombIconPath),
            ("R", SlowTimeIconPath)
        };

        RectTransform bar = canvas.Find("SkillBar") as RectTransform;
        RectTransform hp = canvas.Find("HPBackground") as RectTransform;
        if (bar == null || hp == null || bar.Find("SkillSlotQ") == null)
        {
            Debug.LogWarning("[Chumn HUD] Chưa có ô kỹ năng (Tools > Chumn Shop > Setup Shop Tabs) → bỏ qua.");
            return;
        }

        Rect hpRect = UiLayoutMath.GetRectInCanvas(hp, canvas, Reference);
        float spacing = (hpRect.width - SkillSlotSize - SkillKeyBadgeOffset.x) / (slots.Length - 1);

        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(0f, 1f);
        bar.pivot = new Vector2(0f, 1f);
        bar.sizeDelta = new Vector2(SkillSlotSize + spacing * (slots.Length - 1), SkillSlotSize);
        bar.anchoredPosition = new Vector2(hpRect.xMin, hpRect.yMin - SkillGap - Reference.y);

        for (int i = 0; i < slots.Length; i++)
        {
            RectTransform slot = bar.Find("SkillSlot" + slots[i].key) as RectTransform;
            if (slot != null)
            {
                StyleSkillSlot(slot, i * spacing, slots[i].iconPath);
            }
        }
    }

    private static void IgnoreSlotDim(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null) group = target.AddComponent<CanvasGroup>();
        group.ignoreParentGroups = true;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private static void StyleSkillSlot(RectTransform slot, float x, string iconPath)
    {
        Anchor(slot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(SkillSlotSize, SkillSlotSize));

        Image frame = slot.GetComponent<Image>();
        ChumnUiTheme.ApplyKit(frame, "slot");
        ChumnUiTheme.FitBorder(frame);

        foreach (string n in new[] { "Background", "Backplate", "Icon", "SecondsText", "ReadyFlash", "KeyBadge" }) DestroyChildren(slot, n);

        int order = 0;

        Image backplate = NewImage("Backplate", slot, null, SkillBackplateColor);
        Anchor(backplate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SkillBackplateSize, SkillBackplateSize));
        backplate.raycastTarget = false;
        backplate.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
        backplate.transform.SetSiblingIndex(order++);
        Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        if (iconSprite != null)
        {
            Image icon = NewImage("Icon", slot, iconSprite, Color.white);
            icon.preserveAspect = true;
            Anchor(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            icon.transform.SetSiblingIndex(order++);
        }

        Transform cooldown = slot.Find("CooldownFill");
        if (cooldown != null)
        {
            ((RectTransform)cooldown).sizeDelta = new Vector2(80f, 80f);
            cooldown.SetSiblingIndex(order++);
        }

        TMP_Text seconds = NewText("SecondsText", slot, "");
        Anchor(seconds.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SkillSlotSize, 48f));
        StyleHudText(seconds, UiPalette.ButtonSize, true, UiPalette.Text, TextAlignmentOptions.Center);
        seconds.transform.SetSiblingIndex(order++);

        TMP_Text key = FindText(slot, "KeyLabel");
        if (key != null)
        {
            Image badge = NewImage("KeyBadge", slot, null, TrackColor);
            Anchor(badge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), SkillKeyBadgeOffset, SkillKeyBadgeSize);
            Outline outline = badge.gameObject.AddComponent<Outline>();
            outline.effectColor = UiPalette.Neon;
            outline.effectDistance = SkillKeyOutline;
            IgnoreSlotDim(badge.gameObject);
            badge.transform.SetSiblingIndex(order++);

            Anchor(key.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), SkillKeyBadgeOffset, SkillKeyBadgeSize);
            StyleHudText(key, SkillKeyFontSize, true, UiPalette.Text, TextAlignmentOptions.Center);
            IgnoreSlotDim(key.gameObject);
            key.transform.SetSiblingIndex(order++);
        }

        TMP_Text locked = FindText(slot, "LockedText");
        if (locked != null)
        {
            Anchor(locked.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(120f, 30f));
            StyleHudText(locked, UiPalette.CaptionSize, false, UiPalette.TextMuted, TextAlignmentOptions.Center);
            locked.transform.SetSiblingIndex(order++);
        }

        Image flash = NewImage("ReadyFlash", slot, null, new Color(1f, 1f, 1f, 0f));
        ChumnUiTheme.ApplyKit(flash, "slot", new Color(1f, 1f, 1f, 0f));
        Inset(flash.rectTransform, 0f);
        ChumnUiTheme.FitBorder(flash);
        flash.transform.SetAsLastSibling();

        SkillSlotUI ui = slot.GetComponent<SkillSlotUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("secondsText").objectReferenceValue = seconds;
        so.FindProperty("readyFlash").objectReferenceValue = flash;
        so.FindProperty("frameNormal").colorValue = Color.white;
        so.FindProperty("frameActive").colorValue = UiPalette.Neon;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleWaveAnnouncement(RectTransform canvas)
    {
        WaveAnnouncementUI wave = canvas.GetComponentInChildren<WaveAnnouncementUI>(true);
        if (wave == null || wave.announcementText == null)
        {
            Debug.LogError("[Chumn HUD] Không tìm thấy WaveAnnouncementUI / Announcement Text.");
            return;
        }

        wave.gameObject.SetActive(true);

        TMP_Text title = wave.announcementText;
        DestroyChildren(title.transform, "WaveSubtitle");
        DestroyChildren(canvas, "WaveBanner");

        Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 170f));
        StyleHudText(title, UiPalette.DisplaySize, true, UiPalette.Text, TextAlignmentOptions.Center);
        if (title.font != null)
            title.fontSharedMaterial = ChumnUiTheme.GetTextMaterial(title.font, "Neon Outline", UiPalette.Neon, 0.15f);
        title.characterSpacing = 6f;
        title.text = "WAVE 1";
        title.enabled = false;

        TMP_Text subtitle = NewText("WaveSubtitle", title.transform, "GET READY");
        Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -95f), new Vector2(1000f, 50f));
        StyleHudText(subtitle, UiPalette.ButtonSize, true, UiPalette.Neon, TextAlignmentOptions.Center);
        subtitle.characterSpacing = 8f;
        subtitle.enabled = false;

        UiPulse pulse = subtitle.gameObject.AddComponent<UiPulse>();
        var pulseSo = new SerializedObject(pulse);
        pulseSo.FindProperty("mode").enumValueIndex = (int)UiPulse.Mode.Blink;
        pulseSo.FindProperty("period").floatValue = 0.5f;
        pulseSo.ApplyModifiedPropertiesWithoutUndo();
        pulse.enabled = false;

        RectTransform band = NewRect("WaveBanner", canvas);
        Anchor(band, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(4000f, 260f));
        band.SetSiblingIndex(wave.transform.GetSiblingIndex());
        Image bandImage = band.gameObject.AddComponent<Image>();
        bandImage.color = BandColor;
        bandImage.raycastTarget = false;
        foreach (float y in new[] { 130f, -130f })
        {
            Image line = NewImage(y > 0f ? "TopLine" : "BottomLine", band, null, UiPalette.Neon);
            ChumnUiTheme.ApplyKit(line, "divider", UiPalette.Neon);
            Anchor(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(4000f, 8f));
            ChumnUiTheme.FitBorder(line);
        }

        CanvasGroup group = band.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var so = new SerializedObject(wave);
        so.FindProperty("subtitleText").objectReferenceValue = subtitle;
        so.FindProperty("band").objectReferenceValue = group;
        so.FindProperty("subtitleColor").colorValue = UiPalette.Neon;
        so.FindProperty("bossSubtitleColor").colorValue = UiPalette.Danger;
        so.FindProperty("bossPulse").objectReferenceValue = pulse;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateLowHealthVignette(RectTransform canvas)
    {
        DestroyChildren(canvas, "LowHealthVignette");

        Texture2D tex = UiFallbackSprites.CreateVignette(256, Color.white);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(VignettePath));
            File.WriteAllBytes(VignettePath, tex.EncodeToPNG());
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }

        ChumnUiTheme.ImportSprite(VignettePath, Vector4.zero);

        Color hidden = UiPalette.Danger;
        hidden.a = 0f;
        Image image = NewImage("LowHealthVignette", canvas, AssetDatabase.LoadAssetAtPath<Sprite>(VignettePath), hidden);
        Inset(image.rectTransform, 0f);
        image.raycastTarget = false;
        image.transform.SetSiblingIndex(0);

        LowHealthVignette vignette = image.gameObject.AddComponent<LowHealthVignette>();
        var so = new SerializedObject(vignette);
        so.FindProperty("planetHealth").objectReferenceValue = Object.FindFirstObjectByType<PlanetHealth>(FindObjectsInactive.Include);
        so.FindProperty("image").objectReferenceValue = image;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void DisableHudRaycasts(RectTransform canvas)
    {
        foreach (string group in HudGroups)
        {
            Transform t = canvas.Find(group);
            if (t == null)
                continue;

            foreach (Graphic g in t.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
        }
    }

    private static readonly Vector2 DoublerBadgeOffset = new Vector2(0f, -196f);
    private static readonly Vector2 DoublerBadgeSize = new Vector2(190f, 40f);
    private const float DoublerTextSize = 24f;

    private static void StyleCombo(RectTransform canvas)
    {
        RectTransform hud = canvas.Find("WaveHUD") as RectTransform;
        TMP_Text waveText = FindText(hud, "WaveText");
        TMP_Text meteorText = FindText(hud, "MeteorText");
        if (hud == null || waveText == null || meteorText == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu WaveHUD / WaveText / MeteorText → không tạo chữ combo.");
            return;
        }

        TMP_Text label = FindText(hud, "ComboText");
        if (label == null)
            label = NewText("ComboText", hud, "");
        Anchor(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, ComboRowY), ComboColumnSize);

        StyleHudText(label, UiPalette.BodySize, true, UiPalette.Text, TextAlignmentOptions.Center);
        label.text = "";
        label.alpha = 0f;

        ComboUI ui = label.GetComponent<ComboUI>();
        if (ui == null) ui = label.gameObject.AddComponent<ComboUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static readonly Vector2 ChapterRowSize = new Vector2(592f, 44f);
    private const float ChapterRowY = -54f;
    private const float ChapterPadding = 36f;
    private static readonly Vector2 ChapterLabelSize = new Vector2(120f, 32f);
    private static readonly Vector2 ChapterCountSize = new Vector2(64f, 32f);
    private const float ChapterBarX = 180f;
    private static readonly Vector2 ChapterBarSize = new Vector2(288f, 20f);
    private static readonly Vector2 WaveTickSize = new Vector2(2f, 0f);
    private static readonly Color WaveTickColor = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color FillShineColor = new Color(1f, 1f, 1f, 0.22f);
    private static readonly Vector2 BossMarkerSize = new Vector2(30f, 30f);
    private const int BossMarkerCount = 2;
    private const int ChapterWaveTicks = 10;

    [MenuItem("Tools/Chumn UI/Setup Chapter Progress Bar")]
    private static void SetupChapterProgressMenu()
    {
        PlanetHealthUI hpUi = Object.FindFirstObjectByType<PlanetHealthUI>(FindObjectsInactive.Include);
        if (EditorApplication.isPlaying || hpUi == null)
        {
            Debug.LogError("[Chumn HUD] Thoát Play Mode, mở scene Game rồi chạy lại.");
            return;
        }

        ChumnUiTheme.ResetWarnings();
        RectTransform canvas = (RectTransform)hpUi.transform;
        StyleWaveHud(canvas);
        StyleCombo(canvas);
        StyleDoubler(canvas);
        StyleChapterProgress(canvas);
        EditorSceneManager.MarkSceneDirty(hpUi.gameObject.scene);
        EditorSceneManager.SaveScene(hpUi.gameObject.scene);
        Debug.Log("[Chumn HUD] ✅ Xong thanh tiến trình chương + chữ ĐỢT ở cột phải. Scene đã lưu.");
    }

    private static void StyleChapterProgress(RectTransform canvas)
    {
        RectTransform hud = canvas.Find("WaveHUD") as RectTransform;
        WaveManager waveManager = Object.FindFirstObjectByType<WaveManager>(FindObjectsInactive.Include);
        if (hud == null || waveManager == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu WaveHUD / WaveManager → không tạo thanh chương.");
            return;
        }

        DestroyChildren(hud, "ChapterProgress");
        DestroyChildren(canvas, "ChapterProgress");

        Image plate = NewImage("ChapterProgress", canvas, null, Color.white);
        ChumnUiTheme.ApplyKit(plate, "pill");
        ChumnUiTheme.FitBorder(plate);
        RectTransform root = plate.rectTransform;
        Anchor(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, ChapterRowY), ChapterRowSize);
        root.SetSiblingIndex(hud.GetSiblingIndex() + 1);

        TMP_Text chapterLabel = NewText("ChapterLabel", root, "-");
        Anchor(chapterLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(ChapterPadding, 0f), ChapterLabelSize);
        StyleHudText(chapterLabel, UiPalette.CaptionSize, true, UiPalette.Neon, TextAlignmentOptions.MidlineLeft);

        RectTransform bar = NewRect("ChapterBar", root);
        Anchor(bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(ChapterBarX, 0f), ChapterBarSize);

        Image frame = NewImage("ChapterFrame", bar, null, Color.white);
        ChumnUiTheme.ApplyKit(frame, "bar", Color.white);
        Inset(frame.rectTransform, 0f);
        ChumnUiTheme.FitBorder(frame);
        Vector2 inset = frame.sprite != null
            ? UiKitSpec.GetBarInset(frame.sprite.rect.height, frame.pixelsPerUnitMultiplier)
            : new Vector2(3f, 3f);

        Image trackBg = NewImage("ChapterTrackBg", bar, null, TrackColor);
        Inset(trackBg.rectTransform, inset);
        trackBg.transform.SetSiblingIndex(0);

        RectTransform track = NewRect("ChapterTrack", bar);
        Inset(track, inset);
        track.SetSiblingIndex(1);

        Image fill = NewImage("ChapterFill", track, null, UiPalette.Neon);
        Inset(fill.rectTransform, 0f);
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);

        Image shine = NewImage("ChapterFillShine", fill.transform, null, FillShineColor);
        Inset(shine.rectTransform, 0f);
        shine.rectTransform.anchorMin = new Vector2(0f, 0.55f);

        for (int i = 1; i < ChapterWaveTicks; i++)
        {
            Image tick = NewImage("WaveTick", track, null, WaveTickColor);
            float x = i / (float)ChapterWaveTicks;
            tick.rectTransform.anchorMin = new Vector2(x, 0f);
            tick.rectTransform.anchorMax = new Vector2(x, 1f);
            tick.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tick.rectTransform.anchoredPosition = Vector2.zero;
            tick.rectTransform.sizeDelta = WaveTickSize;
        }

        RectTransform markerLayer = NewRect("ChapterMarkers", bar);
        Inset(markerLayer, inset);
        markerLayer.SetAsLastSibling();

        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>(FindObjectsInactive.Include);
        SpriteRenderer bossRenderer = spawner != null && spawner.BossMeteorPrefab != null
            ? spawner.BossMeteorPrefab.GetComponentInChildren<SpriteRenderer>(true)
            : null;
        Sprite bossSprite = bossRenderer != null ? bossRenderer.sprite : null;
        if (bossSprite == null)
            Debug.LogWarning("[Chumn HUD] Không lấy được sprite Boss (MeteorSpawner > Boss Meteor Prefab) → dấu Boss trên thanh chương là ô trống.");

        var markers = new RectTransform[BossMarkerCount];
        for (int i = 0; i < markers.Length; i++)
        {
            Image marker = NewImage("BossMarker", markerLayer, bossSprite, Color.white);
            marker.preserveAspect = true;
            Anchor(marker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, BossMarkerSize);
            markers[i] = marker.rectTransform;
        }

        TMP_Text countLabel = NewText("ChapterCount", root, "-");
        Anchor(countLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-ChapterPadding, 0f), ChapterCountSize);
        StyleHudText(countLabel, UiPalette.CaptionSize, true, UiPalette.Text, TextAlignmentOptions.MidlineRight);

        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var so = new SerializedObject(root.gameObject.AddComponent<ChapterProgressUI>());
        so.FindProperty("waveManager").objectReferenceValue = waveManager;
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("chapterLabel").objectReferenceValue = chapterLabel;
        so.FindProperty("countLabel").objectReferenceValue = countLabel;
        so.FindProperty("fill").objectReferenceValue = fill.rectTransform;
        SerializedProperty list = so.FindProperty("bossMarkers");
        list.arraySize = markers.Length;
        for (int i = 0; i < markers.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = markers[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleDoubler(RectTransform canvas)
    {
        RectTransform coin = canvas.Find("CoinHUD") as RectTransform;
        if (coin == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu CoinHUD → không tạo ô x2 Coin.");
            return;
        }

        RectTransform badge = coin.Find("DoublerBadge") as RectTransform;
        if (badge == null)
            badge = NewImage("DoublerBadge", coin, null, Color.white).rectTransform;
        Anchor(badge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), DoublerBadgeOffset, DoublerBadgeSize);

        Image pill = badge.GetComponent<Image>();
        ChumnUiTheme.ApplyKit(pill, "pill");
        ChumnUiTheme.FitBorder(pill);
        pill.raycastTarget = false;

        TMP_Text label = FindText(badge, "DoublerText");
        if (label == null)
        {
            label = NewText("DoublerText", badge, "");
            Inset(label.rectTransform, 0f);
        }

        StyleHudText(label, DoublerTextSize, true, UiPalette.Gold, TextAlignmentOptions.Center);
        label.text = CoinDoublerUI.Format(CoinDoubler.Duration);
        label.enabled = true;

        CanvasGroup group = badge.GetComponent<CanvasGroup>();
        if (group == null) group = badge.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        CoinDoublerUI ui = badge.GetComponent<CoinDoublerUI>();
        if (ui == null) ui = badge.gameObject.AddComponent<CoinDoublerUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("group").objectReferenceValue = group;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static readonly Vector2 AmmoSize = new Vector2(200f, 48f);
    private const float AmmoTop = 284f;
    private const float AmmoIconSize = 40f;

    [MenuItem("Tools/Chumn UI/Setup Ammo HUD")]
    private static void SetupAmmoMenu()
    {
        PlanetHealthUI hpUi = Object.FindFirstObjectByType<PlanetHealthUI>(FindObjectsInactive.Include);
        if (EditorApplication.isPlaying || hpUi == null)
        {
            Debug.LogError("[Chumn HUD] Thoát Play Mode, mở scene Game rồi chạy lại.");
            return;
        }

        ChumnUiTheme.ResetWarnings();
        StyleAmmo((RectTransform)hpUi.transform);
        EditorSceneManager.MarkSceneDirty(hpUi.gameObject.scene);
        EditorSceneManager.SaveScene(hpUi.gameObject.scene);
        Debug.Log("[Chumn HUD] ✅ Xong ô số đạn. Scene đã lưu.");
    }

    private static void StyleAmmo(RectTransform canvas)
    {
        RectTransform hp = canvas.Find("HPBackground") as RectTransform;
        Transform skillBar = canvas.Find("SkillBar");
        PlayerGun gun = Object.FindFirstObjectByType<PlayerGun>(FindObjectsInactive.Include);
        if (hp == null || gun == null)
        {
            Debug.LogError("[Chumn HUD] Thiếu HPBackground / PlayerGun → không tạo ô số đạn.");
            return;
        }

        DestroyChildren(canvas, "AmmoHUD");
        Rect hpRect = UiLayoutMath.GetRectInCanvas(hp, canvas, Reference);

        Image pill = NewImage("AmmoHUD", canvas, null, Color.white);
        ChumnUiTheme.ApplyKit(pill, "pill");
        ChumnUiTheme.FitBorder(pill);
        RectTransform root = pill.rectTransform;
        Anchor(root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(hpRect.xMin, -AmmoTop), AmmoSize);
        root.SetSiblingIndex((skillBar != null ? skillBar : hp).GetSiblingIndex() + 1);

        Image icon = NewImage("AmmoIcon", root, AssetDatabase.LoadAssetAtPath<Sprite>(GunIconPath), Color.white);
        icon.preserveAspect = true;
        Anchor(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(AmmoIconSize, AmmoIconSize));

        TMP_Text label = NewText("AmmoText", root, "");
        Inset(label.rectTransform, 0f);
        label.rectTransform.offsetMin = new Vector2(62f, 0f);
        label.rectTransform.offsetMax = new Vector2(-14f, 0f);
        StyleHudText(label, DoublerTextSize, true, UiPalette.Text, TextAlignmentOptions.Center);
        label.text = AmmoUI.Format(GunMagazine.Size);

        Image bar = NewImage("ReloadBar", root, null, TrackColor);
        Anchor(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(AmmoSize.x - 32f, 8f));
        Image fill = NewImage("ReloadFill", bar.transform, null, UiPalette.Gold);
        Inset(fill.rectTransform, 0f);
        bar.gameObject.SetActive(false);

        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var so = new SerializedObject(root.gameObject.AddComponent<AmmoUI>());
        so.FindProperty("gun").objectReferenceValue = gun;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("reloadBar").objectReferenceValue = bar.gameObject;
        so.FindProperty("reloadFill").objectReferenceValue = fill.rectTransform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleHudText(TMP_Text text, float size, bool bold, Color color, TextAlignmentOptions alignment)
    {
        ChumnUiTheme.StyleText(text, size, bold, color, true);
        text.enableAutoSizing = false;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    private static void PlaceCentered(RectTransform rt, Rect parentRect, Vector2 canvasCenter, Vector2 size)
    {
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), canvasCenter - parentRect.center, size);
    }

    private static Sprite LoadLargestSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height)
            .FirstOrDefault();
    }

    private static Image FindImage(Transform parent, string childName)
    {
        Transform t = parent != null ? parent.Find(childName) : null;
        return t != null ? t.GetComponent<Image>() : null;
    }

    private static TMP_Text FindText(Transform parent, string childName)
    {
        Transform t = parent != null ? parent.Find(childName) : null;
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    private static void DestroyChildren(Transform parent, string childName)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName) Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void SetHorizontalFill(Image image)
    {
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillAmount = 1f;
    }

    private static void Inset(RectTransform rt, float inset)
    {
        Inset(rt, new Vector2(inset, inset));
    }

    private static void Inset(RectTransform rt, Vector2 inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = inset;
        rt.offsetMax = -inset;
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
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

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, string text)
    {
        TextMeshProUGUI tmp = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        return tmp;
    }

    private static Color Hex(byte r, byte g, byte b)
    {
        return new Color32(r, g, b, 0xFF);
    }
}
