using UnityEngine;
using UnityEngine.UI;

public class LevelPips : MonoBehaviour
{
    public const int MaxPips = 8;

    [SerializeField] private Image[] pips;
    [SerializeField] private Color filledColor = UiPalette.Neon;
    [SerializeField] private Color emptyColor = new Color32(0x5F, 0x70, 0xA6, 0xFF);

    public void Show(int filled, int total)
    {
        gameObject.SetActive(total > 0);

        if (pips == null)
            return;

        for (int i = 0; i < pips.Length; i++)
        {
            if (pips[i] == null)
                continue;

            pips[i].gameObject.SetActive(i < total);
            pips[i].color = i < filled ? filledColor : emptyColor;
        }
    }

    public static (int filled, int total) GetOldUpgradePips(int level, int maxLevel)
    {
        int total = Mathf.Clamp(maxLevel - 1, 0, MaxPips);
        return (Mathf.Clamp(level - 1, 0, total), total);
    }

    public static (int filled, int total) GetItemPips(int level, int maxLevel)
    {
        int total = Mathf.Clamp(maxLevel, 0, MaxPips);
        return (Mathf.Clamp(level, 0, total), total);
    }
}
