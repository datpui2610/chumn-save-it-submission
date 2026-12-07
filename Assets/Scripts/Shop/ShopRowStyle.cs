using UnityEngine;

public enum ShopRowState
{
    CanBuy,
    TooExpensive,
    Maxed,
    Unavailable
}

public static class ShopRowStyle
{
    private static readonly Color CanBuyColor = UiPalette.Text;
    private static readonly Color TooExpensiveColor = new Color32(0xFF, 0x7A, 0x7A, 0xFF);
    private static readonly Color MaxedColor = new Color32(0xFF, 0xD9, 0x66, 0xFF);
    private static readonly Color UnavailableColor = new Color32(0x7F, 0x88, 0xAD, 0xFF);

    public static readonly Vector2 PricePosition = new Vector2(12f, 0f);
    public static readonly Vector2 PriceSize = new Vector2(66f, 40f);
    private static readonly Vector2 LabelPosition = Vector2.zero;
    private static readonly Vector2 LabelSize = new Vector2(96f, 40f);

    public static ShopRowState GetState(bool isMaxed, bool isUnavailable, bool canAfford)
    {
        if (isMaxed)
            return ShopRowState.Maxed;

        if (isUnavailable)
            return ShopRowState.Unavailable;

        return canAfford ? ShopRowState.CanBuy : ShopRowState.TooExpensive;
    }

    public static Color GetPriceColor(ShopRowState state)
    {
        switch (state)
        {
            case ShopRowState.CanBuy: return CanBuyColor;
            case ShopRowState.TooExpensive: return TooExpensiveColor;
            case ShopRowState.Maxed: return MaxedColor;
            default: return UnavailableColor;
        }
    }

    public static string FormatPrice(int cost, ShopRowState state, string blockedLabel)
    {
        return ShowsCoinIcon(state) ? cost.ToString() : blockedLabel;
    }

    public static bool IsInteractable(ShopRowState state)
    {
        return state == ShopRowState.CanBuy;
    }

    public static bool ShowsCoinIcon(ShopRowState state)
    {
        return state == ShopRowState.CanBuy || state == ShopRowState.TooExpensive;
    }

    public static void GetPriceLayout(ShopRowState state, out Vector2 position, out Vector2 size)
    {
        bool hasCoin = ShowsCoinIcon(state);
        position = hasCoin ? PricePosition : LabelPosition;
        size = hasCoin ? PriceSize : LabelSize;
    }

    public static readonly Color PriceFrameFill = new Color32(0x2E, 0x22, 0x0A, 0xFF);

    public static readonly Vector2 PriceCoinSize = new Vector2(26f, 26f);
    public const float PriceCoinGap = 6f;

    public static void GetCenteredGroup(float textWidth, out float iconX, out float textX)
    {
        float left = -(PriceCoinSize.x + PriceCoinGap + textWidth) / 2f;
        iconX = left + PriceCoinSize.x / 2f;
        textX = left + PriceCoinSize.x + PriceCoinGap + textWidth / 2f;
    }

    public static void ApplyPriceLayout(TMPro.TMP_Text price, ShopRowState state, RectTransform coinIcon)
    {
        RectTransform rt = price.rectTransform;
        Vector2 position;
        Vector2 size;
        if (ShowsCoinIcon(state))
        {
            float textWidth = Mathf.Ceil(price.GetPreferredValues(price.text).x);
            GetCenteredGroup(textWidth, out float iconX, out float textX);
            position = new Vector2(textX, PricePosition.y);
            size = new Vector2(textWidth, PriceSize.y);
            if (coinIcon != null)
            {
                coinIcon.anchoredPosition = new Vector2(iconX, 0f);
                coinIcon.sizeDelta = PriceCoinSize;
            }
        }
        else
        {
            GetPriceLayout(state, out position, out size);
        }

        if (rt.anchoredPosition != position)
            rt.anchoredPosition = position;

        if (rt.sizeDelta != size)
            rt.sizeDelta = size;
    }
}
