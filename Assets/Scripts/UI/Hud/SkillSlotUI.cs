using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillSlotUI : MonoBehaviour
{
    [SerializeField] private ActiveSkill skill;
    [SerializeField] private Image cooldownFill;
    [SerializeField] private Image frame;
    [SerializeField] private TMP_Text keyLabel;
    [SerializeField] private TMP_Text lockedText;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Color frameNormal = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color frameActive = new Color(0.75f, 0.95f, 1f, 1f);

    [Header("Style (tool Style HUD gán, để trống được)")]
    [SerializeField] private TMP_Text secondsText;
    [SerializeField] private Image readyFlash;

    public const float LockedAlpha = 0.6f;

    private const float CoolingKeyAlpha = 0.85f;
    private const float ReadyFlashDuration = 0.3f;

    private bool wasReady = true;
    private float readyTime = -10f;

    private void Update()
    {
        bool owned = skill != null && skill.IsOwned;
        bool ready = owned && skill.CooldownProgress >= 1f && !skill.IsActive;

        if (group != null) group.alpha = GetGroupAlpha(owned);
        if (lockedText != null)
        {
            lockedText.enabled = !owned;
            if (!owned) lockedText.text = Loc.Get("hud.locked");
        }
        if (cooldownFill != null) cooldownFill.fillAmount = owned ? GetFillAmount(skill.CooldownProgress) : 0f;
        if (frame != null) frame.color = owned && skill.IsActive ? frameActive : frameNormal;
        if (keyLabel != null) keyLabel.alpha = GetKeyAlpha(owned, ready);
        if (secondsText != null) secondsText.text = owned && !skill.IsActive ? GetSecondsLabel(skill.CooldownRemaining) : "";

        if (ready && !wasReady)
            readyTime = Time.unscaledTime;

        wasReady = ready || !owned;

        if (readyFlash != null)
        {
            Color c = readyFlash.color;
            c.a = GetReadyFlashAlpha(Time.unscaledTime - readyTime);
            readyFlash.color = c;
        }
    }

    public static float GetGroupAlpha(bool owned)
    {
        return owned ? 1f : LockedAlpha;
    }

    public static float GetKeyAlpha(bool owned, bool ready)
    {
        return !owned || ready ? 1f : CoolingKeyAlpha;
    }

    public static string GetSecondsLabel(float remaining)
    {
        return remaining <= 0f ? "" : Mathf.CeilToInt(remaining).ToString();
    }

    public static float GetReadyFlashAlpha(float elapsed)
    {
        return 1f - Mathf.Clamp01(elapsed / ReadyFlashDuration);
    }

    public static float GetFillAmount(float cooldownProgress)
    {
        return 1f - Mathf.Clamp01(cooldownProgress);
    }
}
