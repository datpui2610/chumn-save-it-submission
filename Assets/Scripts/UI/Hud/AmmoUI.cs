using TMPro;
using UnityEngine;

public class AmmoUI : MonoBehaviour
{
    [SerializeField] private PlayerGun gun;
    [SerializeField] private TMP_Text label;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private GameObject reloadBar;
    [SerializeField] private RectTransform reloadFill;

    private int shownValue = int.MinValue;

    public static string Format(int rounds)
    {
        return rounds + " / ∞";
    }

    public static string FormatReload(float remaining)
    {
        return Loc.Format("hud.reload", Mathf.CeilToInt(remaining));
    }

    private void Awake()
    {
        if (gun == null)
            gun = FindAnyObjectByType<PlayerGun>();

        if (group != null)
            group.alpha = 0f;
    }

    private void OnEnable()
    {
        Loc.Changed += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        Loc.Changed -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        shownValue = int.MinValue;
    }

    private void Update()
    {
        bool visible = gun != null && UpgradeManager.Instance != null && UpgradeManager.Instance.HasGun;
        if (group != null)
            group.alpha = visible ? 1f : 0f;

        if (!visible)
            return;

        GunMagazine magazine = gun.Magazine;
        bool reloading = magazine.IsReloading;

        if (reloadBar != null && reloadBar.activeSelf != reloading)
            reloadBar.SetActive(reloading);

        if (reloading && reloadFill != null)
            reloadFill.anchorMax = new Vector2(magazine.ReloadProgress, 1f);

        int value = reloading ? -Mathf.CeilToInt(magazine.ReloadRemaining) : magazine.Rounds;
        if (label == null || value == shownValue)
            return;

        shownValue = value;
        label.text = reloading ? FormatReload(magazine.ReloadRemaining) : Format(magazine.Rounds);
        label.color = reloading ? UiPalette.Gold : UiPalette.Text;
    }
}
