using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopUpgradeUI : MonoBehaviour
{
    public enum UpgradeType
    {
        AttackDamage,
        AttackSpeed,
        MoveSpeed,
        Gun,
        PlanetRepair
    }

    [Header("Upgrade Type")]
    [SerializeField] private UpgradeType upgradeType;

    [Header("UI")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button upgradeButton;

    [Header("Style (tool Setup Shop Tabs gán, để trống được)")]
    [SerializeField] private LevelPips levelPips;
    [SerializeField] private GameObject priceCoinIcon;

    private PlanetHealth planetHealth;

    private void Start()
    {
        UpdateUI();
    }

    private void Update()
    {
        UpdateUI();
    }

    private (int a, int b, int c, int d) shown;
    private bool dirty = true;

    private void OnEnable()
    {
        dirty = true;
        Loc.Changed += MarkDirty;
    }

    private void OnDisable() { Loc.Changed -= MarkDirty; }

    private void MarkDirty() { dirty = true; }

    private (int, int, int, int) GetShownValues(UpgradeManager upgrades)
    {
        switch (upgradeType)
        {
            case UpgradeType.AttackDamage:
                return (upgrades.AttackDamageLevel, upgrades.GetAttackDamageUpgradeCost(), CanAfford(upgrades.GetAttackDamageUpgradeCost()) ? 1 : 0, upgrades.IsAttackDamageMaxLevel ? 1 : 0);
            case UpgradeType.AttackSpeed:
                return (upgrades.AttackSpeedLevel, upgrades.GetAttackSpeedUpgradeCost(), CanAfford(upgrades.GetAttackSpeedUpgradeCost()) ? 1 : 0, upgrades.IsAttackSpeedMaxLevel ? 1 : 0);
            case UpgradeType.MoveSpeed:
                return (upgrades.MoveSpeedLevel, upgrades.GetMoveSpeedUpgradeCost(), CanAfford(upgrades.GetMoveSpeedUpgradeCost()) ? 1 : 0, upgrades.IsMoveSpeedMaxLevel ? 1 : 0);
            case UpgradeType.Gun:
                return (upgrades.GunLevel, upgrades.GunCost, CanAfford(upgrades.GunCost) ? 1 : 0, upgrades.IsGunMaxLevel ? 1 : 0);
            case UpgradeType.PlanetRepair:
                if (planetHealth == null)
                    planetHealth = FindAnyObjectByType<PlanetHealth>();
                int hp = planetHealth != null ? planetHealth.CurrentHealth : -1;
                int maxHp = planetHealth != null ? planetHealth.MaxHealth : -1;
                return (hp, maxHp, upgrades.PlanetRepairCost, CanAfford(upgrades.PlanetRepairCost) ? 1 : 0);
        }

        return (0, 0, 0, 0);
    }

    private void UpdateUI()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        if (upgrades == null)
            return;

        (int, int, int, int) values = GetShownValues(upgrades);
        if (!dirty && shown == values)
            return;
        dirty = false;
        shown = values;

        UpdateDescription(upgrades);

        switch (upgradeType)
        {
            case UpgradeType.AttackDamage:
                UpdateLeveledUI(upgrades.AttackDamageLevel, upgrades.MaxAttackDamageLevel,
                    upgrades.IsAttackDamageMaxLevel, upgrades.GetAttackDamageUpgradeCost());
                break;

            case UpgradeType.AttackSpeed:
                UpdateLeveledUI(upgrades.AttackSpeedLevel, upgrades.MaxAttackSpeedLevel,
                    upgrades.IsAttackSpeedMaxLevel, upgrades.GetAttackSpeedUpgradeCost());
                break;

            case UpgradeType.MoveSpeed:
                UpdateLeveledUI(upgrades.MoveSpeedLevel, upgrades.MaxMoveSpeedLevel,
                    upgrades.IsMoveSpeedMaxLevel, upgrades.GetMoveSpeedUpgradeCost());
                break;

            case UpgradeType.Gun:
                UpdateGunUI(upgrades);
                break;

            case UpgradeType.PlanetRepair:
                UpdatePlanetRepairUI(upgrades);
                break;
        }
    }

    private TMP_Text descriptionText;
    private bool descriptionLookedUp;

    private void UpdateDescription(UpgradeManager upgrades)
    {
        if (!descriptionLookedUp)
        {
            descriptionLookedUp = true;
            Transform t = transform.Find("DescriptionText");
            descriptionText = t != null ? t.GetComponent<TMP_Text>() : null;
            LocalizedText fixedText = t != null ? t.GetComponent<LocalizedText>() : null;
            if (fixedText != null)
                fixedText.enabled = false;
        }

        if (descriptionText != null)
            descriptionText.text = ShopEffectText.ForUpgrade(upgradeType, upgrades);
    }

    private void UpdateLeveledUI(int level, int maxLevel, bool isMax, int price)
    {
        SetLevelText(Loc.Format("shop.level", level, maxLevel));
        ShowPips(LevelPips.GetOldUpgradePips(level, maxLevel));
        ApplyPrice(ShopRowStyle.GetState(isMax, false, CanAfford(price)), price, Loc.Get("shop.max"));
    }

    private void UpdateGunUI(UpgradeManager upgrades)
    {
        int level = upgrades.GunLevel;
        int price = upgrades.GunCost;

        SetLevelText(level > 0 ? Loc.Format("shop.level", level, UpgradeManager.MaxGunLevel) : Loc.Get("shop.locked"));
        ShowPips(LevelPips.GetItemPips(level, UpgradeManager.MaxGunLevel));
        ApplyPrice(ShopRowStyle.GetState(upgrades.IsGunMaxLevel, false, CanAfford(price)), price, Loc.Get("shop.max"));
    }

    private void UpdatePlanetRepairUI(UpgradeManager upgrades)
    {
        if (planetHealth == null)
        {
            planetHealth = FindAnyObjectByType<PlanetHealth>();
        }

        if (planetHealth != null)
        {
            SetLevelText(Loc.Format("shop.hp", planetHealth.CurrentHealth, planetHealth.MaxHealth));
        }

        bool isFullHealth =
            planetHealth != null &&
            planetHealth.CurrentHealth >= planetHealth.MaxHealth;

        int price = upgrades.PlanetRepairCost;

        ShowPips((0, 0));
        ApplyPrice(ShopRowStyle.GetState(false, isFullHealth, CanAfford(price)), price, Loc.Get("shop.fullhp"));
    }

    private void ApplyPrice(ShopRowState state, int price, string blockedLabel)
    {
        if (priceText != null)
        {
            priceText.text = ShopRowStyle.FormatPrice(price, state, blockedLabel);
            priceText.color = ShopRowStyle.GetPriceColor(state);
            ShopRowStyle.ApplyPriceLayout(priceText, state, priceCoinIcon != null ? (RectTransform)priceCoinIcon.transform : null);
        }

        if (upgradeButton != null)
        {
            upgradeButton.interactable = ShopRowStyle.IsInteractable(state);
        }

        if (priceCoinIcon != null)
        {
            priceCoinIcon.SetActive(ShopRowStyle.ShowsCoinIcon(state));
        }
    }

    private void ShowPips((int filled, int total) pips)
    {
        if (levelPips != null)
        {
            levelPips.Show(pips.filled, pips.total);
        }
    }

    private void SetLevelText(string text)
    {
        if (levelText != null)
        {
            levelText.text = text;
        }
    }

    private static bool CanAfford(int price)
    {
        return CoinManager.Instance != null && CoinManager.Instance.HasEnoughCoins(price);
    }
}
