using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlanetHealthUI : MonoBehaviour
{
    [Header("Planet Health")]
    [SerializeField] private PlanetHealth planetHealth;

    [Header("UI")]
    [SerializeField] private Image hpFill;
    [SerializeField] private TMP_Text hpText;

    [Header("Low Health Warning")]
    [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.3f;
    [SerializeField] private Color lowHealthColor = new Color(1f, 0.15f, 0.15f, 1f);
    [SerializeField] private float pulseSpeed = 6f;

    [Header("Style (tool Style HUD gán, để trống được)")]
    [SerializeField] private HealthBarTrail damageTrail;
    [SerializeField] private Image frame;

    private const float HitFlashDuration = 0.15f;

    private Color frameBase = Color.white;
    private int lastHealth = -1;
    private float hitTime = -10f;

    private void Start()
    {
        if (planetHealth == null)
        {
            planetHealth =
                FindAnyObjectByType<PlanetHealth>();
        }

        if (frame != null)
        {
            frameBase = frame.color;
        }

        UpdateHPUI();
    }

    private void Update()
    {
        UpdateHPUI();
        UpdateHitFlash();
    }

    public static float GetHitFlashAmount(float elapsed)
    {
        return 1f - Mathf.Clamp01(elapsed / HitFlashDuration);
    }

    private void UpdateHitFlash()
    {
        if (planetHealth == null)
            return;

        int health = planetHealth.CurrentHealth;

        if (lastHealth >= 0 && health < lastHealth)
            hitTime = Time.unscaledTime;

        lastHealth = health;

        if (frame != null)
        {
            frame.color = Color.Lerp(frameBase, UiPalette.Danger, GetHitFlashAmount(Time.unscaledTime - hitTime));
        }
    }

    private void UpdateHPUI()
    {
        if (planetHealth == null)
            return;

        float currentHP =
            planetHealth.CurrentHealth;

        float maxHP =
            planetHealth.maxHealth;

        if (hpFill != null)
        {
            float ratio =
                Mathf.Clamp01(
                    currentHP / maxHP
                );

            hpFill.fillAmount =
                ratio;

            if (damageTrail != null)
            {
                damageTrail.SetRatio(ratio);
            }

            if (HealthBarStyle.IsLow(ratio, lowHealthThreshold))
            {
                float pulse =
                    (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;

                hpFill.color =
                    Color.Lerp(
                        lowHealthColor,
                        Color.white,
                        pulse * 0.5f
                    );
            }
            else
            {
                hpFill.color =
                    HealthBarStyle.ShipFillColor;
            }
        }

        if (hpText != null)
        {
            hpText.text =
                Mathf.CeilToInt(currentHP)
                + " / "
                + Mathf.CeilToInt(maxHP);
        }
    }
}
