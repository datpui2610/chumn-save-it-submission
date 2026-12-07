using TMPro;
using UnityEngine;

public class ShopCoinHeaderLayout : MonoBehaviour
{
    [SerializeField] private RectTransform icon;
    [SerializeField] private TMP_Text text;
    [SerializeField] private float gap = 12f;

    private string laidOut;

    public void Configure(RectTransform coinIcon, TMP_Text coinText, float spacing)
    {
        icon = coinIcon;
        text = coinText;
        gap = spacing;
        laidOut = null;
    }

    private void OnEnable()
    {
        laidOut = null;
    }

    private void LateUpdate()
    {
        if (icon == null || text == null || text.text == laidOut)
            return;

        laidOut = text.text;
        RectTransform pill = (RectTransform)transform;
        float textWidth = Mathf.Ceil(text.GetPreferredValues(text.text).x);
        Vector2 offsets = StarAmountLabel.GetGroupOffsets(icon.rect.width, textWidth, gap);

        icon.anchoredPosition = new Vector2(offsets.x, icon.anchoredPosition.y);
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(textWidth + 4f, text.rectTransform.sizeDelta.y);
        text.rectTransform.anchoredPosition = new Vector2(pill.anchoredPosition.x + offsets.y, text.rectTransform.anchoredPosition.y);
    }
}
