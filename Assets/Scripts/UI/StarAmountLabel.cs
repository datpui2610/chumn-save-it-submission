using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StarAmountLabel : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text text;
    [SerializeField] private float gap = 10f;

    public Image Icon => icon;
    public TMP_Text Text => text;

    public static Vector2 GetGroupOffsets(float iconWidth, float textWidth, float gap)
    {
        float total = iconWidth + gap + textWidth;
        float left = -total / 2f;
        return new Vector2(left + iconWidth / 2f, left + iconWidth + gap + textWidth / 2f);
    }

    public void Configure(Image starIcon, TMP_Text amount)
    {
        icon = starIcon;
        text = amount;
    }

    public void SetAmount(string value, Color color)
    {
        if (text == null)
            return;

        text.text = value;
        text.color = color;
        if (icon == null)
            return;

        icon.gameObject.SetActive(true);

        float textWidth = text.GetPreferredValues(value).x;
        float iconWidth = icon.rectTransform.rect.width;
        Vector2 offsets = GetGroupOffsets(iconWidth, textWidth, gap);
        icon.rectTransform.anchoredPosition = new Vector2(offsets.x, icon.rectTransform.anchoredPosition.y);
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(textWidth + 4f, text.rectTransform.sizeDelta.y);
        text.rectTransform.anchoredPosition = new Vector2(offsets.y, text.rectTransform.anchoredPosition.y);
    }

    public void SetPlain(string value, Color color)
    {
        if (icon != null)
            icon.gameObject.SetActive(false);
        if (text == null)
            return;
        text.text = value;
        text.color = color;
        text.rectTransform.anchoredPosition = new Vector2(0f, text.rectTransform.anchoredPosition.y);
        text.rectTransform.sizeDelta = new Vector2(text.GetPreferredValues(value).x + 4f, text.rectTransform.sizeDelta.y);
    }
}
