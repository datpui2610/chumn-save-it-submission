using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnShopTabsSetup
{
    private const string ShieldItemName = "ShieldItem";
    private const string AutoRepairItemName = "AutoRepairItem";
    private const string CoinBonusItemName = "CoinBonusItem";
    private const string BombItemName = "BombItem";
    private const string SlowTimeItemName = "SlowTimeItem";
    private const string DroneItemName = "DroneItem";
    private const string MissileItemName = "MissileItem";
    private const string ComboItemName = "ComboItem";
    private const string LuckyItemName = "LuckyItem";
    private const string UpgradesTabName = "UpgradesTabButton";
    private const string AbilitiesTabName = "AbilitiesTabButton";
    private const string BonusTabName = "BonusTabButton";
    private const string DescriptionName = "DescriptionText";
    private const string ShieldSkillName = "ShieldSkill";
    private const string BombSkillName = "BombSkill";
    private const string SlowTimeSkillName = "SlowTimeSkill";
    private const string DroneSkillName = "DroneSkill";
    private const string MissileSkillName = "MissileSkill";
    private const string DroneSpritePath = "Assets/Art/UI/ShopIcons/icon_drone.png";
    private const string MissileSpritePath = "Assets/Art/UI/ShopIcons/icon_missile.png";
    private const int DroneSortingOrder = 11;
    private const string ShipPassivesName = "ShipPassives";
    private const string SkillBarName = "SkillBar";
    private const float SkillSlotSpacing = 120f;
    private const string PlaneVisualName = "AirplaneVisual";

    private static readonly Color DescriptionColor = new Color(0.8f, 0.85f, 0.9f, 1f);

    [MenuItem("Tools/Chumn Shop/Setup Shop Tabs")]
    private static void SetupShopTabs()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Shop Tabs] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        var oldRows = new Dictionary<ShopUpgradeUI.UpgradeType, GameObject>();
        foreach (ShopUpgradeUI ui in Object.FindObjectsByType<ShopUpgradeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(ui);
            oldRows[(ShopUpgradeUI.UpgradeType)so.FindProperty("upgradeType").enumValueIndex] = ui.gameObject;
        }

        if (!oldRows.TryGetValue(ShopUpgradeUI.UpgradeType.MoveSpeed, out GameObject template))
        {
            Debug.LogError("[Chumn Shop Tabs] Không tìm thấy MoveSpeedItem (ShopUpgradeUI). Mở scene Game rồi chạy lại.");
            return false;
        }

        UpgradeManager upgradeManager = Object.FindFirstObjectByType<UpgradeManager>(FindObjectsInactive.Include);
        if (upgradeManager == null)
        {
            Debug.LogError("[Chumn Shop Tabs] Không tìm thấy UpgradeManager trong scene.");
            return false;
        }

        RectTransform shopPanel = (RectTransform)template.transform.parent;
        Canvas canvas = shopPanel.GetComponentInParent<Canvas>(true);
        TMP_FontAsset font = template.transform.Find("NameText").GetComponent<TMP_Text>().font;

        foreach (string n in new[] { ShieldItemName, AutoRepairItemName, CoinBonusItemName, BombItemName, SlowTimeItemName, DroneItemName, MissileItemName, ComboItemName, LuckyItemName, UpgradesTabName, AbilitiesTabName, BonusTabName })
        {
            Transform old = shopPanel.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        Transform oldBar = canvas.transform.Find(SkillBarName);
        if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);

        foreach (string n in new[] { ShieldSkillName, BombSkillName, SlowTimeSkillName, DroneSkillName, MissileSkillName, ShipPassivesName })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        if (!upgradeManager.TryGetComponent(out ShopCatalog catalog))
        {
            catalog = upgradeManager.gameObject.AddComponent<ShopCatalog>();
        }

        RefreshCatalogTexts(catalog);

        ShieldSkill shieldSkill = new GameObject(ShieldSkillName).AddComponent<ShieldSkill>();
        SpriteRenderer plane = FindSpriteRenderer(PlaneVisualName);
        if (plane == null)
        {
            Debug.LogWarning("[Chumn Shop Tabs] Không tìm thấy AirplaneVisual → Khiên sẽ không bật được. Kiểm tra tên object máy bay.");
        }

        var shieldSo = new SerializedObject(shieldSkill);
        shieldSo.FindProperty("planeRenderer").objectReferenceValue = plane;
        shieldSo.ApplyModifiedPropertiesWithoutUndo();

        BombSkill bombSkill = new GameObject(BombSkillName).AddComponent<BombSkill>();
        SlowTimeSkill slowTimeSkill = new GameObject(SlowTimeSkillName).AddComponent<SlowTimeSkill>();

        CreateAutoWeapons(plane);

        GameObject passives = new GameObject(ShipPassivesName);
        passives.AddComponent<ShipPassives>();
        passives.AddComponent<ComboTracker>();
        ItemDropper dropper = passives.AddComponent<ItemDropper>();
        passives.AddComponent<CoinDoubler>();

        GameObject shieldRow = CreateItemRow(template, shopPanel, ShieldItemName, ShopItemId.Shield);
        GameObject autoRepairRow = CreateItemRow(template, shopPanel, AutoRepairItemName, ShopItemId.AutoRepair);
        GameObject coinBonusRow = CreateItemRow(template, shopPanel, CoinBonusItemName, ShopItemId.CoinBonus);
        GameObject bombRow = CreateItemRow(template, shopPanel, BombItemName, ShopItemId.Bomb);
        GameObject slowTimeRow = CreateItemRow(template, shopPanel, SlowTimeItemName, ShopItemId.SlowTime);
        GameObject droneRow = CreateItemRow(template, shopPanel, DroneItemName, ShopItemId.Drone);
        GameObject missileRow = CreateItemRow(template, shopPanel, MissileItemName, ShopItemId.Missile);
        GameObject comboRow = CreateItemRow(template, shopPanel, ComboItemName, ShopItemId.Combo);
        GameObject luckyRow = CreateItemRow(template, shopPanel, LuckyItemName, ShopItemId.Lucky);

        GameObject[] upgradeRows =
        {
            oldRows.GetValueOrDefault(ShopUpgradeUI.UpgradeType.AttackDamage),
            oldRows.GetValueOrDefault(ShopUpgradeUI.UpgradeType.AttackSpeed),
            oldRows.GetValueOrDefault(ShopUpgradeUI.UpgradeType.MoveSpeed),
            oldRows.GetValueOrDefault(ShopUpgradeUI.UpgradeType.PlanetRepair),
            autoRepairRow,
            coinBonusRow
        };

        GameObject[] abilityRows =
        {
            oldRows.GetValueOrDefault(ShopUpgradeUI.UpgradeType.Gun),
            shieldRow,
            bombRow,
            slowTimeRow,
            droneRow,
            missileRow
        };

        GameObject[] bonusRows = { comboRow, luckyRow };

        Transform continueButton = shopPanel.Find("ContinueButton");
        Button upgradesTab = CreateTabButton(continueButton, shopPanel, UpgradesTabName, "UPGRADES");
        Button abilitiesTab = CreateTabButton(continueButton, shopPanel, AbilitiesTabName, "ABILITIES");
        Button bonusTab = CreateTabButton(continueButton, shopPanel, BonusTabName, "BONUS");

        ShopTabs tabs = shopPanel.GetComponent<ShopTabs>();
        if (tabs == null) tabs = shopPanel.gameObject.AddComponent<ShopTabs>();

        var tabsSo = new SerializedObject(tabs);
        tabsSo.FindProperty("upgradesTab").objectReferenceValue = upgradesTab;
        tabsSo.FindProperty("abilitiesTab").objectReferenceValue = abilitiesTab;
        tabsSo.FindProperty("bonusTab").objectReferenceValue = bonusTab;
        SetArray(tabsSo.FindProperty("upgradeRows"), upgradeRows);
        SetArray(tabsSo.FindProperty("abilityRows"), abilityRows);
        SetArray(tabsSo.FindProperty("bonusRows"), bonusRows);
        tabsSo.ApplyModifiedPropertiesWithoutUndo();

        foreach (GameObject row in upgradeRows) if (row != null) row.SetActive(true);
        foreach (GameObject row in abilityRows) if (row != null) row.SetActive(false);
        foreach (GameObject row in bonusRows) if (row != null) row.SetActive(false);

        CreateSkillBar(canvas.transform, shopPanel, font, ("Q", shieldSkill), ("E", bombSkill), ("R", slowTimeSkill));

        ChumnShopStyle.Apply(tabs);

        (Sprite doubleCoin, Sprite repair) = ChumnPixelSetup.EnsureItemSprites();
        var dropperSo = new SerializedObject(dropper);
        dropperSo.FindProperty("doubleCoinSprite").objectReferenceValue = doubleCoin;
        dropperSo.FindProperty("repairSprite").objectReferenceValue = repair;
        dropperSo.ApplyModifiedPropertiesWithoutUndo();
        if (doubleCoin == null || repair == null)
            Debug.LogWarning("[Chumn Shop Tabs] Thiếu icon_coin_bonus.png / icon_planet_repair.png → vật phẩm rơi dùng đĩa màu tạm.");

        (Sprite droneWorld, Sprite missileWorld) = ChumnPixelSetup.EnsureWorldSprites();
        DroneSkill droneSkill = Object.FindAnyObjectByType<DroneSkill>(FindObjectsInactive.Include);
        if (droneSkill != null && droneWorld != null)
        {
            SpriteRenderer droneRenderer = droneSkill.GetComponent<SpriteRenderer>();
            if (droneRenderer != null) droneRenderer.sprite = droneWorld;
        }

        MissileSkill missileSkill = Object.FindAnyObjectByType<MissileSkill>(FindObjectsInactive.Include);
        if (missileSkill != null && missileWorld != null)
        {
            var missileWorldSo = new SerializedObject(missileSkill);
            missileWorldSo.FindProperty("missileSprite").objectReferenceValue = missileWorld;
            missileWorldSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(shopPanel.gameObject.scene);
        EditorSceneManager.SaveScene(shopPanel.gameObject.scene);

        Debug.Log("[Chumn Shop Tabs] ✅ Xong! Shop 3 bảng (UPGRADES / ABILITIES / BONUS), 9 món mới, Combo + vật phẩm rơi, Khiên Q, Bom E, Làm chậm R, Drone, Tên lửa, nội tại, ô kỹ năng HUD, giao diện mới. Scene đã lưu. Tiếp theo: Setup Missing SFX rồi Style HUD.");
        return true;
    }

    private static void CreateAutoWeapons(SpriteRenderer plane)
    {
        PlayerGun gun = Object.FindFirstObjectByType<PlayerGun>(FindObjectsInactive.Include);
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (gun == null || player == null)
        {
            Debug.LogWarning("[Chumn Shop Tabs] Không tìm thấy PlayerGun / PlayerMovement → Drone và Tên lửa sẽ không bắn được.");
        }

        Object bulletPrefab = null;
        int meteorLayer = 0;
        if (gun != null)
        {
            var gunSo = new SerializedObject(gun);
            bulletPrefab = gunSo.FindProperty("bulletPrefab").objectReferenceValue;
            meteorLayer = gunSo.FindProperty("meteorLayer").intValue;
        }

        DroneSkill drone = new GameObject(DroneSkillName).AddComponent<DroneSkill>();
        SpriteRenderer droneRenderer = drone.GetComponent<SpriteRenderer>();
        droneRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DroneSpritePath);
        droneRenderer.sortingOrder = DroneSortingOrder;
        droneRenderer.enabled = false;

        var droneSo = new SerializedObject(drone);
        droneSo.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
        droneSo.FindProperty("meteorLayer").intValue = meteorLayer;
        droneSo.FindProperty("followTarget").objectReferenceValue = player != null ? player.transform : null;
        droneSo.ApplyModifiedPropertiesWithoutUndo();

        MissileSkill missile = new GameObject(MissileSkillName).AddComponent<MissileSkill>();

        var missileSo = new SerializedObject(missile);
        missileSo.FindProperty("planeRenderer").objectReferenceValue = plane;
        missileSo.FindProperty("missileSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(MissileSpritePath);
        missileSo.FindProperty("meteorLayer").intValue = meteorLayer;
        missileSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void RefreshCatalogTexts(ShopCatalog catalog)
    {
        var so = new SerializedObject(catalog);
        SerializedProperty items = so.FindProperty("items");
        var found = new HashSet<ShopItemId>();

        for (int i = 0; i < items.arraySize; i++)
        {
            SerializedProperty item = items.GetArrayElementAtIndex(i);
            ShopItemId id = (ShopItemId)item.FindPropertyRelative("id").enumValueIndex;
            found.Add(id);

            ShopItemDef def = System.Array.Find(ShopCatalog.CreateDefaultItems(), d => d.id == id);
            if (def == null)
                continue;

            item.FindPropertyRelative("displayName").stringValue = def.displayName;
            item.FindPropertyRelative("description").stringValue = def.description;
        }

        foreach (ShopItemDef def in ShopCatalog.CreateDefaultItems())
        {
            if (found.Contains(def.id))
                continue;

            items.arraySize++;
            SerializedProperty item = items.GetArrayElementAtIndex(items.arraySize - 1);
            item.FindPropertyRelative("id").enumValueIndex = (int)def.id;
            item.FindPropertyRelative("displayName").stringValue = def.displayName;
            item.FindPropertyRelative("description").stringValue = def.description;
            item.FindPropertyRelative("maxLevel").intValue = def.maxLevel;
            item.FindPropertyRelative("baseCost").intValue = def.baseCost;
            item.FindPropertyRelative("costIncrease").intValue = def.costIncrease;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateItemRow(GameObject template, Transform shopPanel, string name, ShopItemId id)
    {
        GameObject row = Object.Instantiate(template, shopPanel);
        row.name = name;

        Object.DestroyImmediate(row.GetComponent<ShopUpgradeUI>());

        Button button = row.GetComponentInChildren<Button>(true);
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        TMP_Text nameText = row.transform.Find("NameText").GetComponent<TMP_Text>();
        TMP_Text priceText = ChumnShopStyle.FindPriceText(row.transform);
        Transform levelTransform = row.transform.Find("LevelText");
        TMP_Text levelText = levelTransform != null ? levelTransform.GetComponent<TMP_Text>() : null;
        TMP_Text buttonLabel = ChumnShopStyle.FindButtonLabel(button);

        Transform existingDescription = row.transform.Find(DescriptionName);
        GameObject descriptionObject = existingDescription != null
            ? existingDescription.gameObject
            : Object.Instantiate(nameText.gameObject, row.transform);
        descriptionObject.name = DescriptionName;
        TMP_Text description = descriptionObject.GetComponent<TMP_Text>();
        description.fontSize = 15f;
        description.fontStyle = FontStyles.Normal;
        description.color = DescriptionColor;
        description.textWrappingMode = TextWrappingModes.NoWrap;

        ShopItemDef def = System.Array.Find(ShopCatalog.CreateDefaultItems(), d => d.id == id);
        nameText.text = def.displayName;
        description.text = def.description;
        priceText.text = ShopItemUI.FormatPrice(def.baseCost, false);
        if (levelText != null) levelText.text = ShopItemUI.FormatLevel(0, def.maxLevel);
        if (buttonLabel != null) buttonLabel.text = ShopItemUI.GetButtonLabel(0, def.maxLevel);

        ShopItemUI ui = row.AddComponent<ShopItemUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("itemId").enumValueIndex = (int)id;
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.FindProperty("descriptionText").objectReferenceValue = description;
        so.FindProperty("levelText").objectReferenceValue = levelText;
        so.FindProperty("priceText").objectReferenceValue = priceText;
        so.FindProperty("buttonLabel").objectReferenceValue = buttonLabel;
        so.FindProperty("buyButton").objectReferenceValue = button;
        so.ApplyModifiedPropertiesWithoutUndo();

        return row;
    }

    private static Button CreateTabButton(Transform continueButton, Transform shopPanel, string name, string label)
    {
        GameObject tab = Object.Instantiate(continueButton.gameObject, shopPanel);
        tab.name = name;

        Button button = tab.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        foreach (LocalizedText copied in tab.GetComponentsInChildren<LocalizedText>(true))
            Object.DestroyImmediate(copied);

        TMP_Text text = ChumnShopStyle.FindButtonLabel(button);
        if (text != null) text.text = label;

        return button;
    }

    private static void CreateSkillBar(Transform canvas, Transform shopPanel, TMP_FontAsset font, params (string key, ActiveSkill skill)[] slots)
    {
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        RectTransform bar = NewRect(SkillBarName, canvas);
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = Vector2.zero;
        bar.anchoredPosition = new Vector2(140f, 120f);
        bar.sizeDelta = new Vector2(110f, 110f);
        bar.SetSiblingIndex(shopPanel.GetSiblingIndex());

        for (int i = 0; i < slots.Length; i++)
        {
            CreateSkillSlot(bar, slots[i].key, slots[i].skill, i, uiSprite, font);
        }
    }

    private static void CreateSkillSlot(RectTransform bar, string key, ActiveSkill skill, int index, Sprite uiSprite, TMP_FontAsset font)
    {
        RectTransform slot = NewRect("SkillSlot" + key, bar);
        slot.sizeDelta = new Vector2(110f, 110f);
        slot.anchoredPosition = new Vector2(index * SkillSlotSpacing, 0f);
        Image frame = slot.gameObject.AddComponent<Image>();
        frame.sprite = uiSprite;
        frame.type = Image.Type.Sliced;
        frame.raycastTarget = false;
        CanvasGroup group = slot.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        Image background = NewImage("Background", slot, uiSprite, new Color(0.08f, 0.1f, 0.15f, 0.9f), new Vector2(100f, 100f));
        background.type = Image.Type.Sliced;

        Image fill = NewImage("CooldownFill", slot, uiSprite, new Color(0f, 0f, 0f, 0.65f), new Vector2(100f, 100f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = false;
        fill.fillAmount = 0f;

        TMP_Text keyLabel = NewText("KeyLabel", slot, font, key, 52f, new Vector2(100f, 70f), new Vector2(0f, 8f));
        TMP_Text lockedText = NewText("LockedText", slot, font, "LOCKED", 16f, new Vector2(100f, 24f), new Vector2(0f, -36f));

        SkillSlotUI ui = slot.gameObject.AddComponent<SkillSlotUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("skill").objectReferenceValue = skill;
        so.FindProperty("cooldownFill").objectReferenceValue = fill;
        so.FindProperty("frame").objectReferenceValue = frame;
        so.FindProperty("keyLabel").objectReferenceValue = keyLabel;
        so.FindProperty("lockedText").objectReferenceValue = lockedText;
        so.FindProperty("group").objectReferenceValue = group;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = size;
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, string text, float size, Vector2 rectSize, Vector2 position)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = rectSize;
        rt.anchoredPosition = position;
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void SetArray(SerializedProperty array, GameObject[] items)
    {
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }

    private static SpriteRenderer FindSpriteRenderer(string objectName)
    {
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sr.gameObject.name == objectName)
                return sr;
        }

        return null;
    }
}
