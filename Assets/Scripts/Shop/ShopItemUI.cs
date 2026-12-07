using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemUI : MonoBehaviour
{
    [SerializeField] private ShopItemId itemId;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text buttonLabel;
    [SerializeField] private Button buyButton;

    [Header("Style (tool Setup Shop Tabs gán, để trống được)")]
    [SerializeField] private LevelPips levelPips;
    [SerializeField] private GameObject priceCoinIcon;

    public ShopItemId ItemId => itemId;

    private string nameKey;
    private string descKey;

    private (int level, int cost, ShopRowState state) shown;
    private bool dirty = true;

    private void OnEnable()
    {
        dirty = true;
        Loc.Changed += MarkDirty;
    }

    private void OnDisable() { Loc.Changed -= MarkDirty; }

    private void MarkDirty() { dirty = true; }

    private void Start()
    {
        if (buyButton != null)
        {
            buyButton.onClick.AddListener(Buy);
        }

        Refresh();
    }

    private void OnDestroy()
    {
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(Buy);
        }
    }

    private void Update()
    {
        Refresh();
    }

    private void Buy()
    {
        if (ShopCatalog.Instance != null)
        {
            ShopCatalog.Instance.TryBuy(itemId);
        }
    }

    private void Refresh()
    {
        ShopCatalog catalog = ShopCatalog.Instance;
        if (catalog == null)
            return;

        ShopItemDef def = catalog.GetDef(itemId);
        if (def == null)
            return;

        int level = catalog.GetLevel(itemId);
        bool isMax = level >= def.maxLevel;
        int cost = catalog.GetNextCost(itemId);
        bool enoughCoins = CoinManager.Instance != null && CoinManager.Instance.CurrentCoins >= cost;
        ShopRowState state = ShopRowStyle.GetState(isMax, false, enoughCoins);

        if (!dirty && shown == (level, cost, state))
            return;
        dirty = false;
        shown = (level, cost, state);

        if (nameKey == null)
        {
            string itemKey = "shop.item." + itemId.ToString().ToLowerInvariant();
            nameKey = itemKey + ".name";
            descKey = itemKey + ".desc";
        }

        if (nameText != null) nameText.text = Loc.GetOr(nameKey, def.displayName);
        string effect = ShopEffectText.ForItem(itemId, level, def.maxLevel);
        if (descriptionText != null) descriptionText.text = string.IsNullOrEmpty(effect) ? Loc.GetOr(descKey, def.description) : effect;
        if (levelText != null) levelText.text = FormatLevel(level, def.maxLevel);
        if (buttonLabel != null) buttonLabel.text = GetButtonLabel(level, def.maxLevel);

        if (priceText != null)
        {
            priceText.text = FormatPrice(cost, isMax);
            priceText.color = ShopRowStyle.GetPriceColor(state);
            ShopRowStyle.ApplyPriceLayout(priceText, state, priceCoinIcon != null ? (RectTransform)priceCoinIcon.transform : null);
        }

        if (buyButton != null)
        {
            buyButton.interactable = ShopRowStyle.IsInteractable(state);
        }

        if (priceCoinIcon != null)
        {
            priceCoinIcon.SetActive(ShopRowStyle.ShowsCoinIcon(state));
        }

        if (levelPips != null)
        {
            (int filled, int total) = LevelPips.GetItemPips(level, def.maxLevel);
            levelPips.Show(filled, total);
        }
    }

    public static string GetButtonLabel(int level, int maxLevel)
    {
        if (level >= maxLevel)
            return Loc.Get("shop.max");

        return Loc.Get(level == 0 ? "shop.buy" : "shop.upgrade");
    }

    public static string FormatLevel(int level, int maxLevel)
    {
        return Loc.Format("shop.level", level, maxLevel);
    }

    public static string FormatPrice(int cost, bool isMax)
    {
        return ShopRowStyle.FormatPrice(cost, isMax ? ShopRowState.Maxed : ShopRowState.CanBuy, Loc.Get("shop.max"));
    }
}
