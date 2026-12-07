using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ShopFunctionsTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn Shop > Setup Shop Tabs rồi thử lại";

    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        Time.timeScale = 1f;
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator Scene_HasShopFunctions_AndTabsSwitchRows()
    {
        yield return LoadGame();

        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);
        Assert.IsNotNull(Object.FindFirstObjectByType<ShieldSkill>(), "Thiếu ShieldSkill" + SetupHint);
        Assert.IsNotNull(Object.FindFirstObjectByType<ShipPassives>(), "Thiếu ShipPassives" + SetupHint);

        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        Assert.IsNotNull(tabs, "Thiếu ShopTabs" + SetupHint);

        ShopItemUI[] items = Object.FindObjectsByType<ShopItemUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        CollectionAssert.AreEquivalent(
            new[] { ShopItemId.Shield, ShopItemId.AutoRepair, ShopItemId.CoinBonus, ShopItemId.Bomb, ShopItemId.SlowTime, ShopItemId.Drone, ShopItemId.Missile, ShopItemId.Combo, ShopItemId.Lucky },
            items.Select(i => i.ItemId).ToArray(),
            "9 dòng món mới (Shop Đợt 4: + COMBO, LUCKY)" + SetupHint);

        GameObject shieldRow = items.Single(i => i.ItemId == ShopItemId.Shield).gameObject;
        GameObject coinRow = items.Single(i => i.ItemId == ShopItemId.CoinBonus).gameObject;
        GameObject bombRow = items.Single(i => i.ItemId == ShopItemId.Bomb).gameObject;
        GameObject slowRow = items.Single(i => i.ItemId == ShopItemId.SlowTime).gameObject;
        GameObject droneRow = items.Single(i => i.ItemId == ShopItemId.Drone).gameObject;
        GameObject missileRow = items.Single(i => i.ItemId == ShopItemId.Missile).gameObject;
        GameObject comboRow = items.Single(i => i.ItemId == ShopItemId.Combo).gameObject;
        GameObject luckyRow = items.Single(i => i.ItemId == ShopItemId.Lucky).gameObject;
        GameObject gunRow = FindUpgradeRow(ShopUpgradeUI.UpgradeType.Gun);
        GameObject moveRow = FindUpgradeRow(ShopUpgradeUI.UpgradeType.MoveSpeed);

        tabs.Show(ShopTabs.AbilitiesTab);
        Assert.IsTrue(shieldRow.activeSelf && gunRow.activeSelf && bombRow.activeSelf && slowRow.activeSelf && droneRow.activeSelf && missileRow.activeSelf, "ABILITIES: hiện đủ 6 dòng");
        Assert.IsFalse(moveRow.activeSelf || coinRow.activeSelf, "ABILITIES: ẩn các dòng UPGRADES");
        Assert.IsFalse(comboRow.activeSelf || luckyRow.activeSelf, "ABILITIES: ẩn các dòng BONUS");

        tabs.Show(ShopTabs.UpgradesTab);
        Assert.IsTrue(moveRow.activeSelf && coinRow.activeSelf, "UPGRADES: hiện các dòng nâng cấp");
        Assert.IsFalse(comboRow.activeSelf || luckyRow.activeSelf, "UPGRADES: ẩn các dòng BONUS");
        Assert.IsFalse(shieldRow.activeSelf || gunRow.activeSelf || bombRow.activeSelf || slowRow.activeSelf || droneRow.activeSelf || missileRow.activeSelf, "UPGRADES: ẩn các dòng ABILITIES");
    }

    [UnityTest]
    public IEnumerator BuyShield_FromShopButton_WhileGamePaused()
    {
        yield return LoadGame();
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);

        CoinManager.Instance.AddCoins(1000);
        int coins = CoinManager.Instance.CurrentCoins;
        int moveSpeedLevel = UpgradeManager.Instance.MoveSpeedLevel;

        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.AbilitiesTab);
        yield return null;
        yield return null;
        Assert.AreEqual(0f, Time.timeScale, "Shop mở phải dừng game");

        ShopItemUI shieldRow = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Shield);
        shieldRow.GetComponentInChildren<Button>().onClick.Invoke();

        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Shield), "Bấm BUY → Khiên cấp 1");
        Assert.AreEqual(coins - 120, CoinManager.Instance.CurrentCoins, "Trừ đúng 120 coin");
        Assert.AreEqual(moveSpeedLevel, UpgradeManager.Instance.MoveSpeedLevel, "Nút dòng mới còn dính OnClick cũ (UpgradeMoveSpeed)");

        yield return null;
        Assert.AreEqual("160", PriceTextOf(shieldRow).text, "Giá cấp 2 chỉ hiện số");

        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Shield));
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Shield));
        Assert.AreEqual(3, ShopCatalog.Instance.GetLevel(ShopItemId.Shield));
        Assert.IsFalse(ShopCatalog.Instance.TryBuy(ShopItemId.Shield), "Đã MAX thì không mua thêm");
        Assert.AreEqual(coins - 120 - 160 - 200, CoinManager.Instance.CurrentCoins);
    }

    [UnityTest]
    public IEnumerator BuyBombAndSlow_FromShopButton_WhileGamePaused()
    {
        yield return LoadGame();
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);

        Assert.AreEqual(120, ShopCatalog.Instance.GetNextCost(ShopItemId.Shield), "Giá Khiên giữ nguyên");
        Assert.AreEqual(60, ShopCatalog.Instance.GetNextCost(ShopItemId.AutoRepair), "Giá Tự sửa giữ nguyên");
        Assert.AreEqual(80, ShopCatalog.Instance.GetNextCost(ShopItemId.CoinBonus), "Giá Thêm coin giữ nguyên");
        Assert.AreEqual(150, ShopCatalog.Instance.GetNextCost(ShopItemId.Bomb), "Bom cấp 1" + SetupHint);
        Assert.AreEqual(130, ShopCatalog.Instance.GetNextCost(ShopItemId.SlowTime), "Làm chậm cấp 1" + SetupHint);

        CoinManager.Instance.AddCoins(1000);
        int coins = CoinManager.Instance.CurrentCoins;

        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.AbilitiesTab);
        yield return null;
        yield return null;
        Assert.AreEqual(0f, Time.timeScale, "Shop mở phải dừng game");

        ShopItemUI[] rows = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None);
        rows.Single(i => i.ItemId == ShopItemId.Bomb).GetComponentInChildren<Button>().onClick.Invoke();
        rows.Single(i => i.ItemId == ShopItemId.SlowTime).GetComponentInChildren<Button>().onClick.Invoke();

        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Bomb));
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.SlowTime));
        Assert.AreEqual(coins - 150 - 130, CoinManager.Instance.CurrentCoins);
        Assert.AreEqual(200, ShopCatalog.Instance.GetNextCost(ShopItemId.Bomb), "Bom cấp 2");
        Assert.AreEqual(170, ShopCatalog.Instance.GetNextCost(ShopItemId.SlowTime), "Làm chậm cấp 2");
        Assert.AreEqual(0, ShopCatalog.Instance.GetLevel(ShopItemId.Shield), "Nút dòng mới không được mua nhầm món khác");
    }

    [UnityTest]
    public IEnumerator BuyDroneAndMissile_FromShopButton_WhileGamePaused()
    {
        yield return LoadGame();
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);

        Assert.AreEqual(200, ShopCatalog.Instance.GetNextCost(ShopItemId.Drone), "Drone cấp 1" + SetupHint);
        Assert.AreEqual(180, ShopCatalog.Instance.GetNextCost(ShopItemId.Missile), "Tên lửa cấp 1" + SetupHint);

        CoinManager.Instance.AddCoins(1000);
        int coins = CoinManager.Instance.CurrentCoins;

        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.AbilitiesTab);
        yield return null;
        yield return null;
        Assert.AreEqual(0f, Time.timeScale, "Shop mở phải dừng game");

        ShopItemUI[] rows = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None);
        rows.Single(i => i.ItemId == ShopItemId.Drone).GetComponentInChildren<Button>().onClick.Invoke();
        rows.Single(i => i.ItemId == ShopItemId.Missile).GetComponentInChildren<Button>().onClick.Invoke();

        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Drone));
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Missile));
        Assert.AreEqual(coins - 200 - 180, CoinManager.Instance.CurrentCoins);
        Assert.AreEqual(300, ShopCatalog.Instance.GetNextCost(ShopItemId.Drone), "Drone cấp 2");
        Assert.AreEqual(260, ShopCatalog.Instance.GetNextCost(ShopItemId.Missile), "Tên lửa cấp 2");
    }

    [UnityTest]
    public IEnumerator Shield_BlocksSmallMeteor_ShipKeepsHealth()
    {
        yield return LoadGame();
        ShieldSkill shield = BuyAndActivateShield();

        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>();
        int health = planet.CurrentHealth;

        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>();
        MeteorHealth meteor = Object.Instantiate(spawner.smallMeteorPrefab, FarAbove(), Quaternion.identity).GetComponent<MeteorHealth>();
        PlaceOnShieldEdge(shield, meteor);

        int destroyedEvents = 0;
        meteor.OnMeteorDestroyed += _ => destroyedEvents++;

        for (int i = 0; i < 5 && meteor != null; i++)
            yield return null;

        Assert.IsTrue(meteor == null, "Meteor trong vòm phải bị Khiên phá");
        Assert.AreEqual(1, destroyedEvents, "Bộ đếm Wave chỉ được giảm đúng 1 lần");
        Assert.AreEqual(health, planet.CurrentHealth, "Khiên bật thì tàu không mất máu");
        Assert.IsTrue(shield.IsActive, "Meteor thường không làm vỡ Khiên");

        MeteorHealth other = Object.Instantiate(spawner.smallMeteorPrefab, new Vector3(0f, 30f, 0f), Quaternion.identity).GetComponent<MeteorHealth>();
        int otherEvents = 0;
        other.OnMeteorDestroyed += _ => otherEvents++;
        other.BlockedByShield();
        other.BlockedByShield();
        Assert.AreEqual(1, otherEvents, "BlockedByShield gọi lặp không được trừ bộ đếm 2 lần");
    }

    [UnityTest]
    public IEnumerator Boss_BreaksShield_AndSurvives()
    {
        yield return LoadGame();
        ShieldSkill shield = BuyAndActivateShield();

        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>();
        GameObject boss = Object.Instantiate(spawner.BossMeteorPrefab, FarAbove(), Quaternion.identity);
        PlaceOnShieldEdge(shield, boss.GetComponent<MeteorHealth>());

        for (int i = 0; i < 5 && shield.IsActive; i++)
            yield return null;

        Assert.IsTrue(boss != null, "Khiên không được phá Boss");
        Assert.IsFalse(shield.IsActive, "Boss chạm vòm → Khiên vỡ");
        Assert.Less(shield.CooldownProgress, 1f, "Khiên vỡ → bắt đầu hồi chiêu");

        Object.Destroy(boss);
    }

    [UnityTest]
    public IEnumerator Shield_HugsPlane_NotBigDome()
    {
        yield return LoadGame();
        ShieldSkill shield = BuyAndActivateShield();
        yield return null;

        SpriteRenderer plane = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>();
        Bounds bounds = plane.bounds;

        Assert.IsTrue(shield.Contains(bounds.center, 0f), "Tâm máy bay (trên thân tàu) phải nằm trong Khiên");
        Assert.IsFalse(shield.Contains(new Vector2(bounds.center.x - 10f, bounds.max.y + 2f), 0f), "Khiên phải ôm sát, không còn vòm cao phía trên");
        Assert.IsFalse(shield.Contains(new Vector2(bounds.min.x - 3f, bounds.center.y), 0f), "Khiên không được tràn xa ra ngoài mũi máy bay");

        Transform dome = plane.transform.Find("ShieldDome");
        Assert.IsNotNull(dome, "Lớp khiên phải gắn vào máy bay (AirplaneVisual/ShieldDome)");
        Assert.IsTrue(dome.gameObject.activeInHierarchy, "Khiên đang bật thì lớp khiên phải hiện");
    }

    [UnityTest]
    public IEnumerator Shop_DrawsAboveHud_GameOverAndPauseOnTop()
    {
        yield return LoadGame();

        Transform canvas = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform.parent;
        int shop = SiblingIndex(canvas, "ShopPanel");

        Assert.Greater(shop, SiblingIndex(canvas, "CoinHUD"), "CoinHUD vẽ đè Shop" + SetupHint);
        Assert.Greater(shop, SiblingIndex(canvas, "WaveHUD"), "WaveHUD vẽ đè Shop" + SetupHint);
        Assert.Greater(SiblingIndex(canvas, "GameOverPanel"), shop, "Game Over phải nằm trên Shop" + SetupHint);
        Assert.Greater(SiblingIndex(canvas, "PausePanel"), shop, "Pause phải nằm trên Shop" + SetupHint);
        Assert.Greater(SiblingIndex(canvas, "GameOverPanel"), SiblingIndex(canvas, "SkillBar"), "Ô Q vẽ đè Game Over" + SetupHint);
    }

    [UnityTest]
    public IEnumerator ShopOpen_HidesWaveHud_CloseShowsAgain()
    {
        yield return LoadGame();
        yield return new WaitForSeconds(0.2f);

        WaveUI ui = Object.FindAnyObjectByType<WaveUI>();
        CanvasGroup hud = ui.waveText.transform.parent.GetComponent<CanvasGroup>();
        Assert.IsNotNull(hud, "WaveHUD phải có CanvasGroup");
        Assert.AreEqual(1f, hud.alpha, 0.01f, "Đang chơi → WaveHUD hiện");

        ShopManager shop = Object.FindFirstObjectByType<ShopManager>();
        shop.OpenShop();
        yield return null;
        yield return null;
        Assert.AreEqual(0f, hud.alpha, 0.01f, "Shop mở → ẩn chữ WAVE + bộ đếm");

        shop.CloseShop();
        yield return null;
        yield return null;
        Assert.AreEqual(1f, hud.alpha, 0.01f, "Đóng Shop → hiện lại");
    }

    [UnityTest]
    public IEnumerator PriceGroup_CenteredInButton_NewFrame()
    {
        const float buttonInnerHalf = 60f;

        yield return LoadGame();
        CoinManager.Instance.SetCoins(0);
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>();
        planet.TakeDamage(10);

        int checkedButtons = 0;
        foreach (int tab in new[] { ShopTabs.UpgradesTab, ShopTabs.AbilitiesTab, ShopTabs.BonusTab })
        {
            tabs.Show(tab);
            yield return null;
            yield return null;

            foreach (Button button in AllRows().Where(r => r.gameObject.activeInHierarchy).Select(r => r.GetComponentInChildren<Button>()).Where(b => b != null))
            {
                Image frame = button.GetComponent<Image>();
                Assert.AreEqual("price_frame", frame.sprite != null ? frame.sprite.name : "", button.name + ": nút giá phải dùng khung mới" + SetupHint);

                RectTransform coin = (RectTransform)button.transform.Find("PriceCoinIcon");
                if (coin == null || !coin.gameObject.activeSelf)
                    continue;

                TMP_Text price = button.transform.Find("PriceText").GetComponent<TMP_Text>();
                price.ForceMeshUpdate();
                float coinLeft = coin.anchoredPosition.x - coin.sizeDelta.x / 2f;
                float coinRight = coin.anchoredPosition.x + coin.sizeDelta.x / 2f;
                float textLeft = price.rectTransform.anchoredPosition.x + price.textBounds.min.x;
                float textRight = price.rectTransform.anchoredPosition.x + price.textBounds.max.x;

                Assert.AreEqual(0f, (coinLeft + textRight) / 2f, 3f, price.text + ": cụm icon + số phải nằm giữa nút" + SetupHint);
                Assert.GreaterOrEqual(textLeft - coinRight, 3f, price.text + ": số dính vào icon coin" + SetupHint);
                Assert.LessOrEqual(textLeft - coinRight, 12f, price.text + ": số cách icon quá xa" + SetupHint);
                Assert.GreaterOrEqual(coinLeft, -buttonInnerHalf, price.text + ": icon chạm viền trái" + SetupHint);
                Assert.LessOrEqual(textRight, buttonInnerHalf, price.text + ": số chạm viền phải" + SetupHint);
                checkedButtons++;
            }
        }

        Assert.GreaterOrEqual(checkedButtons, 10, "Phải kiểm đủ các nút giá có icon coin");
    }

    [UnityTest]
    public IEnumerator BlockedLabels_CenteredInButton_NotCut()
    {
        const float buttonInnerRight = 48f;

        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        tabs.Show(ShopTabs.UpgradesTab);
        yield return null;
        yield return null;

        Transform repair = System.Array.Find(AllRows(), r => r.name == "PlanetRepairItem").transform;
        Button button = repair.GetComponentInChildren<Button>(true);
        TMP_Text price = button.transform.Find("PriceText").GetComponent<TMP_Text>();

        AssertCenteredLabel(price, Loc.Get("shop.fullhp"), buttonInnerRight);
        Assert.IsFalse(button.transform.Find("PriceCoinIcon").gameObject.activeSelf, "FULL HP không có icon coin");

        Object.FindFirstObjectByType<PlanetHealth>().TakeDamage(10);
        yield return null;
        yield return null;
        Assert.IsTrue(button.transform.Find("PriceCoinIcon").gameObject.activeSelf, "Mua được thì hiện icon coin");
        Assert.Greater(price.rectTransform.anchoredPosition.x, 0f, "Giá phải nằm bên phải icon coin");

        tabs.Show(ShopTabs.AbilitiesTab);
        CoinManager.Instance.AddCoins(2000);
        for (int i = 0; i < 3; i++)
            Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Drone));
        yield return null;
        yield return null;

        ShopItemUI drone = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Drone);
        AssertCenteredLabel(drone.GetComponentInChildren<Button>().transform.Find("PriceText").GetComponent<TMP_Text>(), Loc.Get("shop.max"), buttonInnerRight);
    }

    private static void AssertCenteredLabel(TMP_Text label, string expected, float innerRight)
    {
        label.ForceMeshUpdate();

        Assert.AreEqual(expected, label.text);
        Assert.AreEqual(0f, label.rectTransform.anchoredPosition.x, 0.01f, expected + " phải căn giữa nút");
        Assert.IsFalse(label.isTextTruncated, expected + " bị cắt");
        Assert.LessOrEqual(label.textBounds.max.x, innerRight, expected + " tràn sang viền phải của nút");
        Assert.GreaterOrEqual(label.textBounds.min.x, -innerRight, expected + " tràn sang viền trái của nút");
    }

    [UnityTest]
    public IEnumerator Rows_EasyToRead()
    {
        const float nameSize = 30f;
        const float descriptionSize = 20f;
        const float maxDescriptionToName = 0.7f;
        const float minDescriptionContrast = 7f;
        const float minEmptyPipContrast = 3f;
        const float minIconSize = 80f;

        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        Color cardInside = UiPalette.PanelFill;

        foreach (int tab in new[] { ShopTabs.UpgradesTab, ShopTabs.AbilitiesTab, ShopTabs.BonusTab })
        {
            tabs.Show(tab);
            yield return null;
            yield return null;

            foreach (Component row in AllRows().Where(r => r.gameObject.activeSelf))
            {
                string name = row.name;
                TMP_Text nameText = row.transform.Find("NameText").GetComponent<TMP_Text>();
                TMP_Text description = row.transform.Find("DescriptionText").GetComponent<TMP_Text>();
                nameText.ForceMeshUpdate();
                description.ForceMeshUpdate();

                Assert.AreEqual(nameSize, nameText.fontSize, 0.1f, name + ": tên phải giữ đúng cỡ, không bị thu nhỏ" + KitHint);
                Assert.AreEqual(descriptionSize, description.fontSize, 0.1f, name + ": mô tả phải giữ đúng cỡ" + KitHint);
                Assert.LessOrEqual(description.fontSize / nameText.fontSize, maxDescriptionToName, name + ": mô tả to quá so với tên" + KitHint);
                Assert.GreaterOrEqual(ContrastRatio(description.color, cardInside), minDescriptionContrast, name + ": mô tả quá tối" + KitHint);
                Assert.Less(description.color.grayscale, nameText.color.grayscale, name + ": mô tả phải dịu hơn tên" + KitHint);

                RectTransform tileRect = (RectTransform)row.transform.Find("IconTile");
                RectTransform iconRect = (RectTransform)(row.transform.Find("IconTile/Icon") ?? (AwaitsIconArt(name) ? row.transform.Find("IconTile/IconLetter") : null));
                float cardHalfWidth = ((RectTransform)row.transform).sizeDelta.x / 2f;
                Assert.GreaterOrEqual(iconRect.sizeDelta.x, minIconSize, name + ": icon nhỏ" + KitHint);
                Assert.GreaterOrEqual(tileRect.anchoredPosition.x - iconRect.sizeDelta.x / 2f, -cardHalfWidth + 8f, name + ": icon chạm viền thẻ");
                Assert.LessOrEqual(tileRect.anchoredPosition.x + iconRect.sizeDelta.x / 2f, nameText.rectTransform.anchoredPosition.x - nameText.rectTransform.sizeDelta.x / 2f, name + ": icon đè lên chữ");

                Transform pips = row.transform.Find("LevelPips");
                if (pips != null && pips.gameObject.activeSelf)
                {
                    foreach (Image pip in pips.GetComponentsInChildren<Image>(false))
                    {
                        Assert.GreaterOrEqual(ContrastRatio(pip.color, cardInside), minEmptyPipContrast, name + "/" + pip.name + ": vạch cấp quá tối" + KitHint);
                    }
                }

                (float nameBottom, _) = InkRange(nameText);
                (float descriptionBottom, float descriptionTop) = InkRange(description);
                Assert.GreaterOrEqual(nameBottom, descriptionTop, name + ": tên đè lên mô tả");

                TMP_Text levelText = row.transform.Find("LevelText")?.GetComponent<TMP_Text>();
                float lowerTop;
                float lowerBottom;
                if (levelText != null && levelText.gameObject.activeSelf)
                {
                    (lowerBottom, lowerTop) = InkRange(levelText);
                }
                else
                {
                    RectTransform pipsRect = (RectTransform)pips;
                    lowerTop = pipsRect.anchoredPosition.y + pipsRect.sizeDelta.y / 2f;
                    lowerBottom = pipsRect.anchoredPosition.y - pipsRect.sizeDelta.y / 2f;
                }

                Assert.GreaterOrEqual(descriptionBottom, lowerTop, name + ": mô tả đè lên dòng dưới");
                Assert.GreaterOrEqual(lowerBottom, -((RectTransform)row.transform).sizeDelta.y / 2f + 6f, name + ": dòng dưới chạm viền thẻ");
            }
        }
    }

    private static (float bottom, float top) InkRange(TMP_Text text)
    {
        text.ForceMeshUpdate();

        float bottom = float.MaxValue;
        float top = float.MinValue;

        for (int i = 0; i < text.textInfo.characterCount; i++)
        {
            TMP_CharacterInfo character = text.textInfo.characterInfo[i];
            if (!character.isVisible)
                continue;

            bottom = Mathf.Min(bottom, character.bottomLeft.y);
            top = Mathf.Max(top, character.topLeft.y);
        }

        float offset = text.rectTransform.anchoredPosition.y;
        return (bottom + offset, top + offset);
    }

    private static float ContrastRatio(Color a, Color b)
    {
        float lighter = Mathf.Max(Luminance(a), Luminance(b));
        float darker = Mathf.Min(Luminance(a), Luminance(b));
        return (lighter + 0.05f) / (darker + 0.05f);
    }

    private static float Luminance(Color c)
    {
        return 0.2126f * Mathf.GammaToLinearSpace(c.r) + 0.7152f * Mathf.GammaToLinearSpace(c.g) + 0.0722f * Mathf.GammaToLinearSpace(c.b);
    }

    [UnityTest]
    public IEnumerator Rows_StyledOnce()
    {
        yield return LoadGame();

        Transform panel = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform;
        Assert.AreEqual(1, CountChildren(panel, "ShopBackdrop"), "Lớp tối phủ màn hình" + SetupHint);

        Component[] rows = Object.FindObjectsByType<ShopUpgradeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Cast<Component>()
            .Concat(Object.FindObjectsByType<ShopItemUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            .ToArray();
        Assert.AreEqual(14, rows.Length, "14 dòng Shop (Shop Đợt 4: + COMBO, LUCKY)");

        bool hasIconSheet = File.Exists("Assets/Art/UI/shop_icons.png");

        foreach (Component row in rows)
        {
            string name = row.name;
            Assert.AreEqual(1, CountChildren(row.transform, "IconTile"), name + ": ô icon" + SetupHint);
            Assert.AreEqual(1, CountChildren(row.transform, "LevelPips"), name + ": vạch cấp" + SetupHint);
            Assert.AreEqual(1, row.GetComponents<ShopRowPunch>().Length, name + ": ShopRowPunch" + SetupHint);
            Assert.LessOrEqual(CountChildren(row.transform, "RowDivider"), 1, name + ": vạch ngăn bị nhân đôi" + RestyleHint);

            Button button = row.GetComponentInChildren<Button>(true);
            Assert.AreEqual(1, CountChildren(button.transform, "PriceCoinIcon"), name + ": icon coin trên nút" + SetupHint);
            Assert.IsNotNull(button.transform.Find("PriceText"), name + ": giá phải nằm trong nút" + SetupHint);

            TMP_Text nameText = row.transform.Find("NameText").GetComponent<TMP_Text>();
            Assert.AreEqual(TextWrappingModes.NoWrap, nameText.textWrappingMode, name + ": tên không được xuống dòng");

            if (hasIconSheet && !AwaitsIconArt(name))
            {
                Transform icon = row.transform.Find("IconTile/Icon");
                Assert.IsTrue(icon != null && icon.GetComponent<Image>().sprite != null, name + ": thiếu icon dù đã có shop_icons.png");
            }
        }
    }

    [UnityTest]
    public IEnumerator RowNames_FollowLanguage()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.AbilitiesTab);
        yield return null;

        ShopItemUI shieldRow = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Shield);
        TMP_Text name = shieldRow.transform.Find("NameText").GetComponent<TMP_Text>();
        TMP_Text description = shieldRow.transform.Find("DescriptionText").GetComponent<TMP_Text>();

        try
        {
            Loc.SetLanguage(GameLanguage.Vietnamese);
            yield return null;
            Assert.AreEqual(Loc.Get("shop.item.shield.name"), name.text);
            Assert.AreEqual(ShopEffectText.ForItem(ShopItemId.Shield, 0, 3), description.text, "Mô tả có số theo ngôn ngữ (2026-11-28)");
            StringAssert.Contains("giây", description.text);
            Assert.AreNotEqual("SHIELD (Q)", name.text, "Tiếng Việt không còn tên tiếng Anh");

            Loc.SetLanguage(GameLanguage.English);
            yield return null;
            Assert.AreEqual("SHIELD (Q)", name.text, "Đổi ngôn ngữ khi Shop mở → tên đổi ngay");
            Assert.AreEqual("Shield 3s, cooldown 25s", description.text, "Đổi ngôn ngữ khi Shop mở → mô tả đổi ngay");
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }

    [UnityTest]
    public IEnumerator PriceButton_ShowsState_WhilePaused()
    {
        yield return LoadGame();
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);

        CoinManager.Instance.SetCoins(0);
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.AbilitiesTab);
        yield return null;
        yield return null;

        ShopItemUI shieldRow = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Shield);
        Button button = shieldRow.GetComponentInChildren<Button>();
        TMP_Text price = PriceTextOf(shieldRow);

        Assert.IsFalse(button.interactable, "0 coin → nút SHIELD tắt");
        Assert.AreEqual("120", price.text);
        Assert.AreEqual(ShopRowStyle.GetPriceColor(ShopRowState.TooExpensive), price.color, "Thiếu coin → số đỏ");
        AssertPriceReadable(button, price, "thiếu coin");

        CoinManager.Instance.SetCoins(1000);
        yield return null;

        Assert.IsTrue(button.interactable, "Đủ coin → nút bật (cả khi timeScale 0)");
        Assert.AreEqual(ShopRowStyle.GetPriceColor(ShopRowState.CanBuy), price.color);
        AssertPriceReadable(button, price, "đủ coin");
    }

    private static void AssertPriceReadable(Button button, TMP_Text price, string state)
    {
        Color tint = button.interactable ? button.colors.normalColor : button.colors.disabledColor;
        Image image = button.GetComponent<Image>();
        Color inside = image.sprite != null && image.sprite.name == "price_frame" ? ShopRowStyle.PriceFrameFill : Color.white;
        Color fill = inside * image.color * tint;
        Assert.GreaterOrEqual(ContrastRatio(price.color, fill), 4.5f, "Số giá khó đọc trên nút (" + state + ")" + RestyleHint);
    }

    [UnityTest]
    public IEnumerator Punch_ResetsWhenShopClosesMidway()
    {
        yield return LoadGame();
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);

        CoinManager.Instance.AddCoins(1000);
        ShopManager shop = Object.FindFirstObjectByType<ShopManager>();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        shop.OpenShop();
        tabs.Show(ShopTabs.AbilitiesTab);
        yield return null;
        yield return null;

        ShopItemUI shieldRow = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Shield);
        Transform flashTransform = shieldRow.transform.Find("Flash");
        Assert.IsNotNull(flashTransform, "Thiếu lớp chớp Flash" + SetupHint);
        Image flash = flashTransform.GetComponent<Image>();

        shieldRow.GetComponentInChildren<Button>().onClick.Invoke();
        Assert.Greater(flash.color.a, 0.3f, "Bấm mua phải chớp sáng ngay");

        shop.CloseShop();
        shop.OpenShop();
        tabs.Show(ShopTabs.AbilitiesTab);
        yield return null;

        Assert.AreEqual(Vector3.one, shieldRow.transform.localScale, "Dòng kẹt to sau khi đóng Shop giữa lúc nảy");
        Assert.AreEqual(0f, flash.color.a, 0.001f, "Lớp chớp còn sáng");
    }

    [UnityTest]
    public IEnumerator ShopCoin_NumberKeepsGapFromIcon()
    {
        yield return LoadGame();

        Transform panel = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform;
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        yield return null;

        RectTransform icon = panel.Find("CoinPill/CoinIcon") as RectTransform;
        RectTransform text = panel.Find("CoinText") as RectTransform;
        Assert.IsNotNull(icon, "Thiếu icon coin trong ô coin Shop" + SetupHint);
        Assert.IsNotNull(text, "Thiếu CoinText trong Shop");

        float gap = EdgeX(text, panel, 0) - EdgeX(icon, panel, 2);
        Assert.GreaterOrEqual(gap, 10f, "Số coin dính sát icon" + SetupHint);
    }

    private const string KitHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";
    private const string RestyleHint = " — chạy Tools > Chumn Shop > Restyle Shop rồi thử lại";

    [UnityTest]
    public IEnumerator ShopPanel_FlatExceptFrameAndContinue()
    {
        yield return LoadGame();
        Transform panel = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform;

        if (File.Exists("Assets/Art/UI/Kit/panel.png"))
        {
            Assert.AreEqual("panel_clean", SpriteName(panel.Find("PanelFrame")), "Khung bảng chỉ còn viền xanh (2026-11-29)" + KitHint);
            Assert.AreEqual("btn_green", SpriteName(panel.Find("ContinueButton")), "CONTINUE" + KitHint);
        }

        Assert.IsNull(panel.Find("PanelFill"), "Không còn lớp PanelFill" + RestyleHint);
        Assert.IsNull(panel.Find("TabBar"), "Không còn thanh TabBar" + RestyleHint);
        Assert.IsFalse(panel.Find("CoinPill").GetComponent<Image>().enabled, "Ô coin không còn khung" + RestyleHint);
        Assert.AreEqual(UiPalette.ShopBackdrop, panel.Find("ShopBackdrop").GetComponent<Image>().color, "Lớp tối Shop 85%" + RestyleHint);

        foreach (string tab in new[] { "UpgradesTabButton", "AbilitiesTabButton", "BonusTabButton" })
        {
            Image own = panel.Find(tab).GetComponent<Image>();
            Assert.IsNull(own.sprite, tab + ": không còn khung nút" + RestyleHint);
            Assert.AreEqual(0f, own.color.a, 0.001f, tab + ": vùng bấm trong suốt" + RestyleHint);
            Assert.IsTrue(own.raycastTarget, tab + ": vẫn bấm được");
        }

        foreach (Component row in AllRows())
        {
            Assert.IsFalse(row.GetComponent<Image>().enabled, row.name + ": dòng không còn thẻ" + RestyleHint);
            Assert.IsNull(row.GetComponent<Outline>(), row.name + ": bỏ viền Outline cũ" + RestyleHint);
            Assert.IsNull(row.transform.Find("IconTile").GetComponent<Image>(), row.name + ": icon không khung (2026-11-05)" + RestyleHint);
            Assert.AreEqual("price_frame", row.GetComponentInChildren<Button>(true).GetComponent<Image>().sprite.name, row.name + ": nút giá khung mới (2026-11-24)" + RestyleHint);
        }

        LevelPips pips = AllRows()[0].transform.Find("LevelPips").GetComponent<LevelPips>();
        pips.Show(1, 3);
        Assert.AreEqual(UiPalette.Neon, pips.transform.Find("Pip0").GetComponent<Image>().color, "Vạch đầy = Neon" + RestyleHint);
    }

    [UnityTest]
    public IEnumerator Rows_DividerBetweenRowsOnly()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);

        foreach (int tab in new[] { ShopTabs.UpgradesTab, ShopTabs.AbilitiesTab, ShopTabs.BonusTab })
        {
            tabs.Show(tab);
            yield return null;
            Component[] rows = AllRows().Where(r => r.gameObject.activeSelf)
                .OrderByDescending(r => ((RectTransform)r.transform).anchoredPosition.y).ToArray();

            for (int i = 0; i < rows.Length; i++)
            {
                int count = CountChildren(rows[i].transform, "RowDivider");
                Assert.AreEqual(i < rows.Length - 1 ? 1 : 0, count, rows[i].name + ": vạch ngăn" + RestyleHint);
                if (count == 0)
                    continue;

                RectTransform divider = (RectTransform)rows[i].transform.Find("RowDivider");
                float rowHalf = ((RectTransform)rows[i].transform).sizeDelta.y / 2f;
                float gap = ((RectTransform)rows[i].transform).anchoredPosition.y - ((RectTransform)rows[i + 1].transform).anchoredPosition.y;
                Assert.LessOrEqual(divider.sizeDelta.y, 3f, rows[i].name + ": vạch ngăn phải mảnh");
                Assert.Less(divider.GetComponent<Image>().color.a, 0.5f, rows[i].name + ": vạch ngăn phải mờ");
                Assert.LessOrEqual(divider.anchoredPosition.y + divider.sizeDelta.y / 2f, -rowHalf, rows[i].name + ": vạch đè lên dòng mình");
                Assert.GreaterOrEqual(divider.anchoredPosition.y - divider.sizeDelta.y / 2f, rowHalf - gap, rows[i].name + ": vạch đè lên dòng dưới");
            }
        }
    }

    [UnityTest]
    public IEnumerator Tabs_UnderlineMarksOpenTab()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        string[] names = { "UpgradesTabButton", "AbilitiesTabButton", "BonusTabButton" };

        for (int open = 0; open < names.Length; open++)
        {
            tabs.Show(open);
            yield return null;

            for (int i = 0; i < names.Length; i++)
            {
                Button tab = tabs.transform.Find(names[i]).GetComponent<Button>();
                Assert.AreEqual(1, CountChildren(tab.transform, "TabUnderline"), names[i] + ": gạch chân" + RestyleHint);
                Assert.AreEqual("TabUnderline", tab.targetGraphic.name, names[i] + ": gạch chân là phần được tô" + RestyleHint);

                Color c = tab.targetGraphic.color;
                Assert.AreEqual(1f, c.a, 0.001f, names[i] + ": gạch chân phải đục để nhấn thấy tối đi" + RestyleHint);
                if (i == open)
                    Assert.AreEqual(UiPalette.Neon, c, names[i] + ": tab đang mở gạch chân neon" + RestyleHint);
                else
                    Assert.Less(c.grayscale, UiPalette.Neon.grayscale * 0.5f, names[i] + ": tab khác gạch chân tối" + RestyleHint);
            }
        }
    }

    [UnityTest]
    public IEnumerator ShopContent_FitsInsideFrame()
    {
        yield return LoadGame();

        RectTransform panel = (RectTransform)Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform;
        Assert.LessOrEqual(panel.rect.height, 1000f, "Bảng Shop phải vừa màn cao 1080");

        float limitX = panel.rect.width * 0.5f - 30f;
        float limitY = panel.rect.height * 0.5f - 30f;

        var items = new System.Collections.Generic.List<RectTransform>();
        foreach (string name in new[] { "ShopTitle", "CoinPill", "CoinText", "UpgradesTabButton", "AbilitiesTabButton", "BonusTabButton", "ContinueButton" })
            items.Add((RectTransform)panel.Find(name));
        foreach (Component row in AllRows())
            items.Add((RectTransform)row.transform);

        foreach (RectTransform item in items)
        {
            Vector2 c = item.anchoredPosition;
            Vector2 half = item.sizeDelta * 0.5f;
            Assert.LessOrEqual(Mathf.Abs(c.x) + half.x, limitX, item.name + " tràn ngang khỏi khung" + KitHint);
            Assert.LessOrEqual(Mathf.Abs(c.y) + half.y, limitY, item.name + " tràn dọc khỏi khung" + KitHint);
        }
    }

    [UnityTest]
    public IEnumerator CloseShop_FlagsImmediately_PanelHidesAfterTransition()
    {
        yield return LoadGame();

        ShopManager shop = Object.FindFirstObjectByType<ShopManager>();
        Assert.IsNotNull(shop.shopPanel.GetComponent<UiPanelTransition>(), "ShopPanel thiếu UiPanelTransition" + KitHint);

        shop.OpenShop();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(Vector3.one, shop.shopPanel.transform.localScale, "Mở xong: bảng đúng cỡ");

        shop.CloseShop();
        Assert.IsFalse(shop.IsShopOpen, "Cờ logic đổi ngay");
        Assert.AreEqual(1f, Time.timeScale, "Game chạy lại ngay");
        Assert.IsTrue(shop.shopPanel.activeSelf, "Bảng còn hiện trong lúc mờ dần");

        yield return new WaitForSecondsRealtime(0.2f);
        Assert.IsFalse(shop.shopPanel.activeSelf, "Mờ xong thì tắt bảng");
    }

    [UnityTest]
    public IEnumerator Shop_Texts_UseUiFont_WhenAvailable()
    {
        yield return LoadGame();

        if (!File.Exists("Assets/Fonts/ChakraPetch-Bold SDF.asset"))
            Assert.Ignore("Chưa có font Chakra Petch (bỏ qua kiểm tra font)");

        Transform panel = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform;
        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
            StringAssert.StartsWith("ChakraPetch", text.font.name, text.name + " chưa dùng font Chakra Petch" + KitHint);
    }

    [UnityTest]
    public IEnumerator ShopTitle_Visible_AllTextsNotCutOff()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        yield return null;

        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>();

        TMP_Text title = tabs.transform.Find("ShopTitle").GetComponent<TMP_Text>();
        title.ForceMeshUpdate();
        Assert.AreEqual(Loc.Get("shop.title"), title.text);
        Assert.LessOrEqual(title.preferredHeight, title.rectTransform.rect.height + 0.5f, "Ô chữ SHOP thấp hơn chiều cao dòng" + KitHint);

        foreach (int tab in new[] { ShopTabs.UpgradesTab, ShopTabs.AbilitiesTab })
        {
            tabs.Show(tab);
            yield return null;

            foreach (TMP_Text text in tabs.GetComponentsInChildren<TMP_Text>(false))
            {
                text.ForceMeshUpdate();
                Assert.IsFalse(text.isTextTruncated, text.transform.parent.name + "/" + text.name + " đang bị cắt: " + text.text + KitHint);
            }
        }
    }

    [UnityTest]
    public IEnumerator ShopTitle_RenderedText_InsideFrame_LeftOfCoins([Values(GameLanguage.Vietnamese, GameLanguage.English)] GameLanguage language)
    {
        Loc.SetLanguage(language);
        try
        {
            yield return LoadGame();
            Object.FindFirstObjectByType<ShopManager>().OpenShop();
            yield return new WaitForSecondsRealtime(0.3f);

            RectTransform panel = (RectTransform)Object.FindFirstObjectByType<ShopTabs>().transform;
            TMP_Text title = panel.Find("ShopTitle").GetComponent<TMP_Text>();
            RectTransform pill = (RectTransform)panel.Find("CoinPill");
            RectTransform coinIcon = (RectTransform)pill.Find("CoinIcon");
            Assert.AreEqual(Loc.Get("shop.title"), title.text);
            Assert.Less(title.fontSize, UiPalette.TitleSize, "Tiêu đề Shop phải nhỏ hơn cỡ cũ 56" + KitHint);

            title.ForceMeshUpdate();
            Bounds b = title.textBounds;
            float left = panel.InverseTransformPoint(title.rectTransform.TransformPoint(b.min)).x;
            float right = panel.InverseTransformPoint(title.rectTransform.TransformPoint(b.max)).x;
            float iconLeft = panel.InverseTransformPoint(coinIcon.TransformPoint(coinIcon.rect.min)).x;

            Assert.GreaterOrEqual(left, -panel.rect.width * 0.5f + 52f, "Chữ " + title.text + " lòi ra mép trái khung" + KitHint);
            Assert.LessOrEqual(right, iconLeft - 12f, "Chữ " + title.text + " chạm icon coin" + KitHint);
            Assert.AreEqual(pill.anchoredPosition.y, title.rectTransform.anchoredPosition.y, 4f, "Tiêu đề phải cùng hàng với ô coin");
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }

    [UnityTest]
    public IEnumerator Rows_RewriteTextOnlyWhenSomethingChanges()
    {
        yield return LoadGame();
        CoinManager.Instance.SetCoins(0);
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.AbilitiesTab);
        yield return null;
        yield return null;

        ShopItemUI shieldRow = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Shield);
        TMP_Text shieldName = shieldRow.transform.Find("NameText").GetComponent<TMP_Text>();
        TMP_Text shieldPrice = shieldRow.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "PriceText");
        string realName = shieldName.text;

        shieldName.text = "x";
        yield return null;
        yield return null;
        Assert.AreEqual("x", shieldName.text, "Không có gì đổi mà dòng vẫn ghi lại chữ mỗi khung");

        Color before = shieldPrice.color;
        CoinManager.Instance.SetCoins(5000);
        yield return null;
        Assert.AreEqual(realName, shieldName.text, "Coin đổi → dòng phải vẽ lại");
        Assert.AreNotEqual(before, shieldPrice.color, "Đủ coin → màu số giá đổi");

        try
        {
            shieldName.text = "x";
            Loc.SetLanguage(Loc.Current == GameLanguage.Vietnamese ? GameLanguage.English : GameLanguage.Vietnamese);
            yield return null;
            Assert.AreEqual(Loc.Get("shop.item.shield.name"), shieldName.text, "Đổi ngôn ngữ → dòng phải vẽ lại");
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }

        Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).Show(ShopTabs.UpgradesTab);
        yield return null;
        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>();
        TMP_Text hp = FindUpgradeRow(ShopUpgradeUI.UpgradeType.PlanetRepair).transform.Find("LevelText").GetComponent<TMP_Text>();
        hp.text = "x";
        yield return null;
        Assert.AreEqual("x", hp.text, "Dòng sửa tàu: không có gì đổi mà vẫn ghi lại chữ");

        planet.TakeDamage(10);
        yield return null;
        Assert.AreEqual(Loc.Format("shop.hp", planet.CurrentHealth, planet.MaxHealth), hp.text, "Máu đổi → vẽ lại");
    }

    [UnityTest]
    public IEnumerator PlanetRepair_ShowsShipHp_AndFollowsDamage()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        yield return null;

        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>();
        GameObject row = FindUpgradeRow(ShopUpgradeUI.UpgradeType.PlanetRepair);
        Transform level = row.transform.Find("LevelText");
        Assert.IsNotNull(level, "PLANET REPAIR thiếu ô LevelText" + KitHint);
        Assert.IsTrue(level.gameObject.activeInHierarchy, "Ô HP của PLANET REPAIR đang tắt" + KitHint);

        TMP_Text text = level.GetComponent<TMP_Text>();
        Assert.AreEqual(Loc.Format("shop.hp", planet.CurrentHealth, planet.MaxHealth), text.text);

        planet.TakeDamage(10);
        yield return null;
        Assert.AreEqual(Loc.Format("shop.hp", planet.CurrentHealth, planet.MaxHealth), text.text);

        text.ForceMeshUpdate();
        Assert.IsFalse(text.isTextTruncated, "Chữ HP bị cắt" + KitHint);
        StringAssert.StartsWith("ChakraPetch", text.font.name, "Chữ HP chưa dùng font Chakra Petch" + KitHint);
    }

    [UnityTest]
    public IEnumerator Descriptions_ShortAndUpToDate()
    {
        yield return LoadGame();
        yield return null;

        foreach (Component row in AllRows())
        {
            string description = row.transform.Find("DescriptionText").GetComponent<TMP_Text>().text;
            Assert.LessOrEqual(description.Length, 28, row.name + ": mô tả quá dài: " + description + KitHint);
        }

        Component gun = System.Array.Find(AllRows(), r => r.name == "GunItem");
        StringAssert.Contains("right mouse", gun.transform.Find("DescriptionText").GetComponent<TMP_Text>().text, "Súng bắn bằng chuột phải" + KitHint);

        foreach (ShopItemDef def in ShopCatalog.CreateDefaultItems())
            Assert.AreEqual(def.description, ShopCatalog.Instance.GetDef(def.id).description, def.id + ": mô tả trong scene còn cũ" + KitHint);
    }

    private static bool AwaitsIconArt(string rowName)
    {
        if (rowName == "ComboItem") return !File.Exists("Assets/Art/UI/ShopIcons/icon_combo.png");
        if (rowName == "LuckyItem") return !File.Exists("Assets/Art/UI/ShopIcons/icon_lucky.png");
        return false;
    }

    [UnityTest]
    public IEnumerator Descriptions_ShowNextLevelNumbers()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<WaveManager>().StopWaves();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        ShopTabs tabs = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include);
        tabs.Show(ShopTabs.UpgradesTab);
        yield return null;

        Component damage = System.Array.Find(AllRows(), r => r.name == "AttackDamageItem");
        Assert.IsNotNull(damage, "Thiếu dòng AttackDamageItem");
        Assert.AreEqual(Loc.Format("shop.effect.attackdamage", 1), damage.transform.Find("DescriptionText").GetComponent<TMP_Text>().text);

        tabs.Show(ShopTabs.AbilitiesTab);
        yield return null;
        ShopItemUI shield = Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Single(i => i.ItemId == ShopItemId.Shield);
        TMP_Text shieldText = shield.transform.Find("DescriptionText").GetComponent<TMP_Text>();
        Assert.AreEqual(ShopEffectText.ForItem(ShopItemId.Shield, 0, 3), shieldText.text, "Khiên cấp 1: 3 giây");

        ShopCatalog.Instance.TryGrantFreeLevel(ShopItemId.Shield);
        yield return null;
        Assert.AreEqual(ShopEffectText.ForItem(ShopItemId.Shield, 1, 3), shieldText.text, "Mua xong → ghi cấp tiếp theo (4 giây)");
        Assert.AreNotEqual(ShopEffectText.ForItem(ShopItemId.Shield, 0, 3), shieldText.text);
    }

    [UnityTest]
    public IEnumerator CoinHeader_CenteredOverPriceColumn()
    {
        yield return LoadGame();
        Object.FindFirstObjectByType<WaveManager>().StopWaves();
        Object.FindFirstObjectByType<ShopManager>().OpenShop();
        yield return new WaitForSecondsRealtime(0.4f);

        Transform panel = Object.FindFirstObjectByType<ShopTabs>(FindObjectsInactive.Include).transform;
        RectTransform icon = panel.Find("CoinPill/CoinIcon") as RectTransform;
        TMP_Text text = panel.Find("CoinText").GetComponent<TMP_Text>();
        Component row = AllRows().First(r => r.gameObject.activeInHierarchy);
        RectTransform price = (RectTransform)row.GetComponentInChildren<Button>(true).transform;
        float priceCenter = (EdgeX(price, panel, 0) + EdgeX(price, panel, 2)) * 0.5f;

        foreach (int coins in new[] { 40, 1250 })
        {
            CoinManager.Instance.AddCoins(coins - CoinManager.Instance.CurrentCoins);
            yield return null;
            yield return null;

            text.ForceMeshUpdate();
            float textRight = panel.InverseTransformPoint(text.rectTransform.TransformPoint(text.textBounds.max)).x;
            float groupCenter = (EdgeX(icon, panel, 0) + textRight) * 0.5f;
            Assert.AreEqual(priceCenter, groupCenter, 6f, coins + " coin: cụm icon + số phải thẳng tâm nút giá" + RestyleHint);
            Assert.GreaterOrEqual(EdgeX(text.rectTransform, panel, 0) - EdgeX(icon, panel, 2), 10f, "Số coin dính sát icon");
        }
    }

    private static Component[] AllRows()
    {
        return Object.FindObjectsByType<ShopUpgradeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Cast<Component>()
            .Concat(Object.FindObjectsByType<ShopItemUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            .ToArray();
    }

    private static string SpriteName(Transform t)
    {
        Assert.IsNotNull(t, "Thiếu object");
        Sprite sprite = t.GetComponent<Image>().sprite;
        return sprite != null ? sprite.name : "(không có sprite)";
    }

    private static float EdgeX(RectTransform rect, Transform space, int corner)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return space.InverseTransformPoint(corners[corner]).x;
    }

    private static int SiblingIndex(Transform canvas, string childName)
    {
        Transform child = canvas.Find(childName);
        Assert.IsNotNull(child, "Canvas thiếu " + childName);
        return child.GetSiblingIndex();
    }

    private static int CountChildren(Transform parent, string childName)
    {
        int count = 0;
        foreach (Transform child in parent)
        {
            if (child.name == childName) count++;
        }

        return count;
    }

    private static TMP_Text PriceTextOf(Component row)
    {
        Transform price = row.GetComponentInChildren<Button>(true).transform.Find("PriceText");
        Assert.IsNotNull(price, row.name + ": giá phải nằm trong nút" + SetupHint);
        return price.GetComponent<TMP_Text>();
    }

    private static ShieldSkill BuyAndActivateShield()
    {
        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog" + SetupHint);
        ShieldSkill shield = Object.FindFirstObjectByType<ShieldSkill>();
        Assert.IsNotNull(shield, "Thiếu ShieldSkill" + SetupHint);

        CoinManager.Instance.AddCoins(500);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Shield), "Mua Khiên");
        Assert.IsTrue(shield.TryActivate(), "Bật Khiên (Q)");
        Assert.IsTrue(shield.IsActive);
        return shield;
    }

    private static Vector3 FarAbove()
    {
        return GameObject.Find("AirplaneVisual").transform.position + new Vector3(-10f, 40f, 0f);
    }

    private static void PlaceOnShieldEdge(ShieldSkill shield, MeteorHealth meteor)
    {
        float radius = ShieldSkill.GetMeteorRadius(meteor);
        Vector3 top = GameObject.Find("AirplaneVisual").transform.position + new Vector3(-10f, 25f, 0f);

        for (float dy = 0f; dy < 40f; dy += 0.05f)
        {
            Vector3 point = top - new Vector3(0f, dy, 0f);
            if (shield.Contains(point, radius))
            {
                meteor.transform.position = point;
                Physics2D.SyncTransforms();
                return;
            }
        }

        Assert.Fail("Không tìm thấy mép Khiên phía trên thân tàu");
    }

    private static GameObject FindUpgradeRow(ShopUpgradeUI.UpgradeType type)
    {
        foreach (ShopUpgradeUI ui in Object.FindObjectsByType<ShopUpgradeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ui.name == RowName(type))
                return ui.gameObject;
        }

        Assert.Fail("Không tìm thấy dòng " + type);
        return null;
    }

    private static string RowName(ShopUpgradeUI.UpgradeType type)
    {
        return type == ShopUpgradeUI.UpgradeType.Gun ? "GunItem" : type + "Item";
    }
}
