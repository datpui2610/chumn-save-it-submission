using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum SkinCardState
{
    Equipped,
    Owned,
    Buyable,
    TooExpensive,
}

public class SkinPanel : MonoBehaviour
{
    [Serializable]
    public class SkinCardView
    {
        public Button button;
        public Image preview;
        public TMP_Text nameText;
        public TMP_Text priceText;
        public GameObject equippedBadge;
        public StarAmountLabel priceLabel;
    }

    [Serializable]
    public class DetailView
    {
        public GameObject root;
        public TMP_Text nameText;
        public Image preview;
        public TMP_Text perkText;
        public TMP_Text priceText;
        public StarAmountLabel priceLabel;
        public Button actionButton;
        public TMP_Text actionLabel;
        public Button closeButton;
    }

    [SerializeField] private SkinData[] skins;
    [SerializeField] private SkinCardView[] cards;
    [SerializeField] private Button chumnTab;
    [SerializeField] private Button shipTab;
    [SerializeField] private TMP_Text starText;
    [SerializeField] private StarAmountLabel starLabel;
    [SerializeField] private DetailView detail;

    private int detailIndex = -1;
    private const float DisabledActionAlpha = 0.45f;

    private SkinTarget currentTarget = SkinTarget.Chumn;
    private readonly List<SkinSettings> shown = new List<SkinSettings>();

    public SkinTarget CurrentTarget => currentTarget;

    public static SkinCardState GetCardState(SkinSettings skin, SkinSettings equipped, int stars)
    {
        if (equipped != null && skin.skinId == equipped.skinId)
            return SkinCardState.Equipped;

        if (SkinManager.Owns(skin))
            return SkinCardState.Owned;

        return stars >= skin.price ? SkinCardState.Buyable : SkinCardState.TooExpensive;
    }

    public static Material GetPreviewMaterial(SkinSettings skin)
    {
        return SkinApplier.UsesArt(skin) ? null : SkinMaterials.GetMaterial(skin);
    }

    public static Rect GetPreviewBox(SkinTarget target)
    {
        return target == SkinTarget.Chumn
            ? new Rect(new Vector2(0f, 58f), new Vector2(240f, 180f))
            : new Rect(new Vector2(0f, 70f), new Vector2(240f, 200f));
    }

    public static string GetPriceText(SkinCardState state, int price)
    {
        switch (state)
        {
            case SkinCardState.Equipped: return Loc.Get("skins.equipped");
            case SkinCardState.Owned: return Loc.Get("skins.equip");
            default: return price.ToString();
        }
    }

    public static string GetActionLabel(SkinCardState state, int price, int stars)
    {
        switch (state)
        {
            case SkinCardState.Equipped: return Loc.Get("skins.equipped");
            case SkinCardState.Owned: return Loc.Get("skins.equip");
            case SkinCardState.Buyable: return Loc.Get("skins.buy");
            default: return Loc.Format("skins.need", Mathf.Max(0, price - stars));
        }
    }

    public static bool IsActionInteractable(SkinCardState state)
    {
        return state == SkinCardState.Buyable || state == SkinCardState.Owned;
    }

    public static Rect GetDetailPreviewBox(SkinTarget target)
    {
        return target == SkinTarget.Ship
            ? new Rect(new Vector2(0f, 70f), new Vector2(760f, 240f))
            : new Rect(new Vector2(0f, 70f), new Vector2(300f, 260f));
    }

    public bool IsDetailOpen => detail != null && detail.root != null && detail.root.activeSelf;

    public void ConfigureDetail(DetailView view)
    {
        detail = view;
        WireButtons();
    }

    public void Configure(SkinData[] skinList, SkinCardView[] cardViews, Button chumn, Button ship, TMP_Text stars)
    {
        skins = skinList;
        cards = cardViews;
        chumnTab = chumn;
        shipTab = ship;
        starText = stars;
        WireButtons();
    }

    private void Awake()
    {
        WireButtons();
        CaptureTabSprites();
    }

    private Sprite tabActiveSprite;
    private Sprite tabInactiveSprite;

    private void CaptureTabSprites()
    {
        if (tabActiveSprite != null || chumnTab == null || shipTab == null)
            return;
        Image chumnImage = chumnTab.targetGraphic as Image;
        Image shipImage = shipTab.targetGraphic as Image;
        tabActiveSprite = chumnImage != null ? chumnImage.sprite : null;
        tabInactiveSprite = shipImage != null ? shipImage.sprite : null;
    }

    private void UpdateTabs()
    {
        CaptureTabSprites();
        if (tabActiveSprite == null || tabInactiveSprite == null)
            return;
        SetTabSprite(chumnTab, currentTarget == SkinTarget.Chumn);
        SetTabSprite(shipTab, currentTarget == SkinTarget.Ship);
    }

    private void SetTabSprite(Button tab, bool active)
    {
        Image image = tab != null ? tab.targetGraphic as Image : null;
        if (image != null)
            image.sprite = active ? tabActiveSprite : tabInactiveSprite;
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void OnDisable()
    {
        CloseDetail();
    }

    private void WireButtons()
    {
        if (chumnTab != null)
        {
            chumnTab.onClick.RemoveAllListeners();
            chumnTab.onClick.AddListener(() => ShowTarget(SkinTarget.Chumn));
        }

        if (shipTab != null)
        {
            shipTab.onClick.RemoveAllListeners();
            shipTab.onClick.AddListener(() => ShowTarget(SkinTarget.Ship));
        }

        if (detail != null && detail.actionButton != null)
        {
            detail.actionButton.onClick.RemoveAllListeners();
            detail.actionButton.onClick.AddListener(OnDetailAction);
        }

        if (detail != null && detail.closeButton != null)
        {
            detail.closeButton.onClick.RemoveAllListeners();
            detail.closeButton.onClick.AddListener(() => CloseDetail());
        }

        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null || cards[i].button == null)
                continue;

            int index = i;
            cards[i].button.onClick.RemoveAllListeners();
            cards[i].button.onClick.AddListener(() => OnCardClicked(index));
        }
    }

    public void ShowTarget(SkinTarget target)
    {
        CloseDetail();
        currentTarget = target;
        Refresh();
    }

    private SkinSettings[] AllSettings()
    {
        var all = new List<SkinSettings>();
        if (skins != null)
        {
            foreach (SkinData skin in skins)
            {
                if (skin != null)
                    all.Add(skin.Settings);
            }
        }

        return all.ToArray();
    }

    public void Refresh()
    {
        UpdateTabs();
        SkinSettings[] all = AllSettings();
        SkinSettings equipped = SkinManager.GetEquipped(currentTarget, all);
        int stars = StarWallet.Balance;

        shown.Clear();
        foreach (SkinSettings skin in all)
        {
            if (skin.target == currentTarget)
                shown.Add(skin);
        }

        if (cards != null)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                SkinCardView card = cards[i];
                if (card == null)
                    continue;

                bool exists = i < shown.Count;
                if (card.button != null) card.button.gameObject.SetActive(exists);
                if (!exists)
                    continue;

                SkinSettings skin = shown[i];
                SkinCardState state = GetCardState(skin, equipped, stars);

                if (card.nameText != null) card.nameText.text = Loc.GetOr("skin." + skin.skinId + ".name", skin.displayName);
                Color priceColor = state == SkinCardState.TooExpensive ? UiPalette.Danger : UiPalette.Text;
                ShowPrice(card.priceLabel, card.priceText, state, skin.price, priceColor);

                if (card.equippedBadge != null) card.equippedBadge.SetActive(state == SkinCardState.Equipped);
                if (card.button != null) card.button.interactable = HasDetail || state != SkinCardState.TooExpensive;

                if (card.preview != null)
                {
                    card.preview.sprite = skin.previewSprite;
                    card.preview.material = GetPreviewMaterial(skin);
                    Rect box = GetPreviewBox(skin.target);
                    card.preview.rectTransform.anchoredPosition = box.position;
                    card.preview.rectTransform.sizeDelta = box.size;
                }
            }
        }

        if (starLabel != null)
            starLabel.SetAmount(stars.ToString(), UiPalette.Gold);
        else if (starText != null)
            starText.text = StarWallet.FormatBalance(stars);

        RefreshDetail();
    }

    private bool HasDetail => detail != null && detail.root != null;

    private static void ShowPrice(StarAmountLabel label, TMP_Text text, SkinCardState state, int price, Color color)
    {
        string value = GetPriceText(state, price);
        bool isNumber = state == SkinCardState.Buyable || state == SkinCardState.TooExpensive;
        if (label != null)
        {
            if (isNumber) label.SetAmount(value, color);
            else label.SetPlain(value, color);
        }
        else if (text != null)
        {
            text.text = value;
            text.color = color;
        }
    }

    public void OnCardClicked(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= shown.Count)
            return;

        if (HasDetail)
        {
            OpenDetail(cardIndex);
            return;
        }

        BuyOrEquip(shown[cardIndex]);
    }

    public void OpenDetail(int cardIndex)
    {
        if (!HasDetail || cardIndex < 0 || cardIndex >= shown.Count)
            return;

        detailIndex = cardIndex;
        detail.root.SetActive(true);
        detail.root.transform.SetAsLastSibling();
        RefreshDetail();
    }

    public bool CloseDetail()
    {
        detailIndex = -1;
        if (!IsDetailOpen)
            return false;

        detail.root.SetActive(false);
        return true;
    }

    public void OnDetailAction()
    {
        if (!IsDetailOpen || detailIndex < 0 || detailIndex >= shown.Count)
            return;

        if (BuyOrEquip(shown[detailIndex]))
            CloseDetail();
    }

    private void RefreshDetail()
    {
        if (!IsDetailOpen || detailIndex < 0 || detailIndex >= shown.Count)
            return;

        SkinSettings skin = shown[detailIndex];
        SkinSettings equipped = SkinManager.GetEquipped(currentTarget, AllSettings());
        int stars = StarWallet.Balance;
        SkinCardState state = GetCardState(skin, equipped, stars);

        if (detail.nameText != null) detail.nameText.text = Loc.GetOr("skin." + skin.skinId + ".name", skin.displayName);
        if (detail.perkText != null) detail.perkText.text = Loc.GetOr(SkinPerks.DescriptionKey(skin.skinId), "");
        if (detail.preview != null)
        {
            detail.preview.sprite = skin.previewSprite;
            detail.preview.material = GetPreviewMaterial(skin);
            Rect box = GetDetailPreviewBox(skin.target);
            detail.preview.rectTransform.anchoredPosition = box.position;
            detail.preview.rectTransform.sizeDelta = box.size;
        }

        Color priceColor = state == SkinCardState.TooExpensive ? UiPalette.Danger : UiPalette.Gold;
        ShowPrice(detail.priceLabel, detail.priceText, state, skin.price, priceColor);

        if (detail.actionLabel != null) detail.actionLabel.text = GetActionLabel(state, skin.price, stars);
        if (detail.actionButton != null)
        {
            bool canAct = IsActionInteractable(state);
            detail.actionButton.interactable = canAct;
            CanvasGroup group = detail.actionButton.GetComponent<CanvasGroup>();
            if (group == null) group = detail.actionButton.gameObject.AddComponent<CanvasGroup>();
            group.alpha = canAct ? 1f : DisabledActionAlpha;
        }
    }

    private bool BuyOrEquip(SkinSettings skin)
    {
        SkinSettings equipped = SkinManager.GetEquipped(currentTarget, AllSettings());
        SkinCardState state = GetCardState(skin, equipped, StarWallet.Balance);
        bool chosen = state == SkinCardState.Owned || (state == SkinCardState.Buyable && SkinManager.Buy(skin));

        if (chosen)
            SkinManager.Equip(skin);

        Refresh();
        return chosen;
    }
}
