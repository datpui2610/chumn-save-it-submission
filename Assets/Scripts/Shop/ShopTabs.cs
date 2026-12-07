using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopTabs : MonoBehaviour
{
    public const int UpgradesTab = 0;
    public const int AbilitiesTab = 1;
    public const int BonusTab = 2;

    [SerializeField] private Button upgradesTab;
    [SerializeField] private Button abilitiesTab;
    [SerializeField] private GameObject[] upgradeRows;
    [SerializeField] private GameObject[] abilityRows;
    [SerializeField] private Button bonusTab;
    [SerializeField] private GameObject[] bonusRows;
    [SerializeField] private Color activeColor = new Color(1f, 0.85f, 0.4f, 1f);
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.45f);

    [Header("Chữ tab (tool Setup Shop Tabs gán, để trống được)")]
    [SerializeField] private TMP_Text upgradesLabel;
    [SerializeField] private TMP_Text abilitiesLabel;
    [SerializeField] private TMP_Text bonusLabel;
    [SerializeField] private Color activeLabelColor = new Color32(0x3A, 0x2A, 0x00, 0xFF);
    [SerializeField] private Color inactiveLabelColor = new Color32(0x9A, 0xA3, 0xC7, 0xFF);

    public int CurrentTab { get; private set; }

    private void Awake()
    {
        if (upgradesTab != null) upgradesTab.onClick.AddListener(() => Show(UpgradesTab));
        if (abilitiesTab != null) abilitiesTab.onClick.AddListener(() => Show(AbilitiesTab));
        if (bonusTab != null) bonusTab.onClick.AddListener(() => Show(BonusTab));
    }

    private void OnEnable()
    {
        Show(UpgradesTab);
    }

    public void Show(int tab)
    {
        CurrentTab = tab;

        SetRows(upgradeRows, tab == UpgradesTab);
        SetRows(abilityRows, tab == AbilitiesTab);
        SetRows(bonusRows, tab == BonusTab);

        Tint(upgradesTab, tab == UpgradesTab);
        Tint(abilitiesTab, tab == AbilitiesTab);
        Tint(bonusTab, tab == BonusTab);

        TintLabel(upgradesLabel, tab == UpgradesTab);
        TintLabel(abilitiesLabel, tab == AbilitiesTab);
        TintLabel(bonusLabel, tab == BonusTab);
    }

    private static void SetRows(GameObject[] rows, bool visible)
    {
        if (rows == null)
            return;

        foreach (GameObject row in rows)
        {
            if (row != null)
            {
                row.SetActive(visible);
            }
        }
    }

    private void Tint(Button button, bool selected)
    {
        if (button != null && button.targetGraphic != null)
        {
            button.targetGraphic.color = selected ? activeColor : inactiveColor;
        }
    }

    private void TintLabel(TMP_Text label, bool selected)
    {
        if (label != null)
        {
            label.color = selected ? activeLabelColor : inactiveLabelColor;
        }
    }
}
