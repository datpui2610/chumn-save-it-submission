using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ShopBonusTabTest
{
    private const string SetupHint = " — chạy Tools > Chumn Shop > Setup Shop Tabs, Tools > Chumn UI > Setup Missing SFX rồi Tools > Chumn Pixel > Pixelate Game Sprites";
    private static readonly string[] TabNames = { "UpgradesTabButton", "AbilitiesTabButton", "BonusTabButton" };

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    private static ShopTabs Tabs => Object.FindAnyObjectByType<ShopTabs>(FindObjectsInactive.Include);

    private static T Field<T>(object target, string name) where T : class
    {
        FieldInfo info = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(info, "Thiếu field " + name);
        return info.GetValue(target) as T;
    }

    [UnityTest]
    public IEnumerator TabLabels_ShowTabNames_NotContinue()
    {
        Loc.SetLanguage(GameLanguage.Vietnamese);
        yield return LoadGame();

        Object.FindAnyObjectByType<ShopManager>().OpenShop();
        yield return null;

        string[] keys = { "shop.tab.upgrades", "shop.tab.abilities", "shop.tab.bonus" };
        for (int i = 0; i < TabNames.Length; i++)
        {
            Button tab = Object.FindObjectsByType<Button>(FindObjectsInactive.Include).FirstOrDefault(b => b.name == TabNames[i]);
            Assert.IsNotNull(tab, TabNames[i] + SetupHint);
            TMP_Text label = tab.GetComponentsInChildren<TMP_Text>(true).First();
            LocalizedText localized = label.GetComponent<LocalizedText>();
            Assert.IsTrue(localized == null || localized.Key == keys[i], TabNames[i] + " gắn sai mã dịch: " + (localized != null ? localized.Key : "") + SetupHint);

            Assert.AreEqual(Loc.Get(keys[i]), label.text, TabNames[i] + " phải ghi tên tab, không phải TIẾP TỤC" + SetupHint);
        }
    }

    [UnityTest]
    public IEnumerator Scene_HasBonusItems_AndComponents()
    {
        yield return LoadGame();

        ShopItemUI[] items = Object.FindObjectsByType<ShopItemUI>(FindObjectsInactive.Include);
        Assert.AreEqual(9, items.Length, "7 món cũ + COMBO + LUCKY" + SetupHint);
        Assert.IsTrue(items.Any(i => i.ItemId == ShopItemId.Combo && i.name == "ComboItem"), "Dòng ComboItem" + SetupHint);
        Assert.IsTrue(items.Any(i => i.ItemId == ShopItemId.Lucky && i.name == "LuckyItem"), "Dòng LuckyItem" + SetupHint);

        ShipPassives passives = Object.FindAnyObjectByType<ShipPassives>();
        Assert.IsNotNull(passives, "Thiếu ShipPassives" + SetupHint);
        Assert.IsNotNull(passives.GetComponent<ComboTracker>(), "ComboTracker trên ShipPassives" + SetupHint);
        Assert.IsNotNull(passives.GetComponent<CoinDoubler>(), "CoinDoubler trên ShipPassives" + SetupHint);

        ItemDropper dropper = passives.GetComponent<ItemDropper>();
        Assert.IsNotNull(dropper, "ItemDropper trên ShipPassives" + SetupHint);

        Sprite doubleCoin = Field<Sprite>(dropper, "doubleCoinSprite");
        Sprite repair = Field<Sprite>(dropper, "repairSprite");
        Assert.IsNotNull(doubleCoin, "Hình x2 Coin" + SetupHint);
        Assert.IsNotNull(repair, "Hình Hộp sửa tàu" + SetupHint);
        Assert.AreEqual(FilterMode.Point, doubleCoin.texture.filterMode, "Hình vật phẩm là pixel" + SetupHint);
        Assert.AreEqual(FilterMode.Point, repair.texture.filterMode, "Hình vật phẩm là pixel" + SetupHint);
        Assert.AreEqual(1f / PixelWorld.CellSize, doubleCoin.pixelsPerUnit, 0.01f, "1 texel = 1 ô chuẩn" + SetupHint);
        Assert.IsNotNull(Field<AudioClip>(dropper, "pickupSFX"), "Âm nhặt đồ" + SetupHint);
    }

    [UnityTest]
    public IEnumerator BonusTab_ShowsOnlyComboAndLucky()
    {
        yield return LoadGame();
        ShopTabs tabs = Tabs;
        Assert.IsNotNull(tabs, "Thiếu ShopTabs" + SetupHint);

        tabs.Show(ShopTabs.BonusTab);
        Assert.AreEqual(ShopTabs.BonusTab, tabs.CurrentTab);

        string[] visible = Object.FindObjectsByType<ShopItemUI>(FindObjectsInactive.Include).Where(i => i.gameObject.activeSelf).Select(i => i.name).OrderBy(n => n).ToArray();
        CollectionAssert.AreEqual(new[] { "ComboItem", "LuckyItem" }, visible, "BONUS: đúng 2 dòng" + SetupHint);
        Assert.IsFalse(Object.FindObjectsByType<ShopUpgradeUI>(FindObjectsInactive.Include).Any(u => u.gameObject.activeSelf), "BONUS: ẩn mọi dòng cũ");

        tabs.Show(ShopTabs.UpgradesTab);
        Assert.IsFalse(GameObject.Find("ComboItem") != null || GameObject.Find("LuckyItem") != null, "UPGRADES: ẩn 2 dòng BONUS");
        tabs.Show(ShopTabs.AbilitiesTab);
        Assert.IsFalse(GameObject.Find("ComboItem") != null || GameObject.Find("LuckyItem") != null, "ABILITIES: ẩn 2 dòng BONUS");
    }

    [UnityTest]
    public IEnumerator ThreeTabs_SameRow_NoOverlap_LabelsFit()
    {
        yield return LoadGame();
        Transform panel = Tabs.transform;

        RectTransform[] tabs = TabNames.Select(n => (RectTransform)panel.Find(n)).ToArray();
        for (int i = 0; i < tabs.Length; i++)
            Assert.IsNotNull(tabs[i], "Thiếu " + TabNames[i] + SetupHint);

        for (int i = 1; i < tabs.Length; i++)
        {
            Assert.AreEqual(tabs[0].anchoredPosition.y, tabs[i].anchoredPosition.y, 0.5f, "3 tab cùng hàng");
            float leftEdge = tabs[i].anchoredPosition.x - tabs[i].sizeDelta.x / 2f;
            float previousRight = tabs[i - 1].anchoredPosition.x + tabs[i - 1].sizeDelta.x / 2f;
            Assert.GreaterOrEqual(leftEdge, previousRight, TabNames[i - 1] + " chồng lên " + TabNames[i]);
        }

        foreach (RectTransform tab in tabs)
        {
            TMP_Text label = tab.GetComponentInChildren<TMP_Text>(true);
            label.ForceMeshUpdate();
            Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 0.5f, tab.name + ": chữ tràn khỏi nút");
        }

        Assert.AreEqual("BONUS", panel.Find("BonusTabButton").GetComponentInChildren<TMP_Text>(true).text);
    }

    [UnityTest]
    public IEnumerator BuyCombo_FromPriceButton_WhileShopPaused()
    {
        yield return LoadGame();
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
        CoinManager.Instance.AddCoins(1000);
        int coins = CoinManager.Instance.CurrentCoins;

        Object.FindAnyObjectByType<ShopManager>().OpenShop();
        yield return null;
        Assert.AreEqual(0f, Time.timeScale, "Shop dừng game");

        Tabs.Show(ShopTabs.BonusTab);
        yield return null;
        Button buy = GameObject.Find("ComboItem").GetComponentInChildren<Button>(true);
        buy.onClick.Invoke();
        yield return null;

        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(ShopItemId.Combo), "Mua COMBO cấp 1");
        Assert.AreEqual(coins - 100, CoinManager.Instance.CurrentCoins, "Giá cấp 1 = 100");
    }
}
