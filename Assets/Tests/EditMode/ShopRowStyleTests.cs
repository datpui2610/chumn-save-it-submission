using NUnit.Framework;
using UnityEngine;

public class ShopRowStyleTests
{
    [TestCase(false, false, true, ShopRowState.CanBuy)]
    [TestCase(false, false, false, ShopRowState.TooExpensive)]
    [TestCase(true, false, true, ShopRowState.Maxed)]
    [TestCase(true, true, false, ShopRowState.Maxed)]
    [TestCase(false, true, true, ShopRowState.Unavailable)]
    public void GetState(bool isMaxed, bool isUnavailable, bool canAfford, ShopRowState expected)
    {
        Assert.AreEqual(expected, ShopRowStyle.GetState(isMaxed, isUnavailable, canAfford));
    }

    [Test]
    public void PriceColors_AreDistinct_TooExpensiveIsRed()
    {
        var states = (ShopRowState[])System.Enum.GetValues(typeof(ShopRowState));
        for (int i = 0; i < states.Length; i++)
        {
            for (int j = i + 1; j < states.Length; j++)
            {
                Assert.AreNotEqual(ShopRowStyle.GetPriceColor(states[i]), ShopRowStyle.GetPriceColor(states[j]),
                    states[i] + " và " + states[j] + " trùng màu");
            }
        }

        Color red = ShopRowStyle.GetPriceColor(ShopRowState.TooExpensive);
        Assert.AreEqual(0xFF / 255f, red.r, 0.01f);
        Assert.AreEqual(0x7A / 255f, red.g, 0.01f);
        Assert.AreEqual(0x7A / 255f, red.b, 0.01f);
    }

    [Test]
    public void CanBuyPrice_IsBright_OnKitGoldButton()
    {
        Color price = ShopRowStyle.GetPriceColor(ShopRowState.CanBuy);
        Assert.Greater(price.grayscale, 0.7f);
    }

    [Test]
    public void FormatPrice_NumberOnlyWhenBuyable()
    {
        Assert.AreEqual("75", ShopRowStyle.FormatPrice(75, ShopRowState.CanBuy, "MAX"));
        Assert.AreEqual("75", ShopRowStyle.FormatPrice(75, ShopRowState.TooExpensive, "MAX"));
        Assert.AreEqual("OWNED", ShopRowStyle.FormatPrice(0, ShopRowState.Maxed, "OWNED"));
        Assert.AreEqual("FULL HP", ShopRowStyle.FormatPrice(40, ShopRowState.Unavailable, "FULL HP"));
    }

    [TestCase(ShopRowState.CanBuy, true, true)]
    [TestCase(ShopRowState.TooExpensive, false, true)]
    [TestCase(ShopRowState.Maxed, false, false)]
    [TestCase(ShopRowState.Unavailable, false, false)]
    public void InteractableAndCoinIcon(ShopRowState state, bool interactable, bool coinIcon)
    {
        Assert.AreEqual(interactable, ShopRowStyle.IsInteractable(state));
        Assert.AreEqual(coinIcon, ShopRowStyle.ShowsCoinIcon(state));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void PriceGroup_IconAndNumber_CenteredOnButton(int digits)
    {
        float textWidth = 14f * digits;
        ShopRowStyle.GetCenteredGroup(textWidth, out float iconX, out float textX);

        float left = iconX - ShopRowStyle.PriceCoinSize.x / 2f;
        float right = textX + textWidth / 2f;
        Assert.AreEqual(0f, (left + right) / 2f, 0.001f, "cụm icon + số phải nằm giữa nút");
        Assert.AreEqual(ShopRowStyle.PriceCoinGap, (textX - textWidth / 2f) - (iconX + ShopRowStyle.PriceCoinSize.x / 2f), 0.001f, "khoảng icon – số");
        Assert.GreaterOrEqual(ShopRowStyle.PriceCoinGap, 4f);
    }

    [TestCase(ShopRowState.Maxed)]
    [TestCase(ShopRowState.Unavailable)]
    public void PriceLayout_WithoutCoin_CenteredAndWide(ShopRowState state)
    {
        ShopRowStyle.GetPriceLayout(state, out Vector2 position, out Vector2 size);

        Assert.AreEqual(0f, position.x, 0.001f, "Căn giữa nút");
        Assert.AreEqual(96f, size.x, 0.001f, "Dùng hết bề ngang trong viền");
    }
}
