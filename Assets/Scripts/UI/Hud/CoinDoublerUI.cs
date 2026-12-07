using TMPro;
using UnityEngine;

public class CoinDoublerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private CanvasGroup group;

    public static string Format(float remaining)
    {
        return Loc.Format("hud.doubler", Mathf.CeilToInt(remaining));
    }

    private void Awake()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();

        if (label == null)
            label = GetComponentInChildren<TMP_Text>(true);

        if (group != null)
            group.alpha = 0f;
    }

    private void Update()
    {
        CoinDoubler doubler = CoinDoubler.Instance;
        bool active = doubler != null && doubler.IsActive;

        if (group != null)
            group.alpha = active ? 1f : 0f;

        if (active && label != null)
            label.text = Format(doubler.Remaining);
    }
}
