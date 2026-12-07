using UnityEngine;

public class PlanetDamageFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlanetHealth planetHealth;
    [SerializeField] private SpriteRenderer planetRenderer;

    [Header("Hit Flash")]
    [SerializeField] private Color hitColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private float hitFlashDuration = 0.15f;

    [Header("Low Health")]
    [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.3f;
    [SerializeField] private Color lowHealthColor = new Color(1f, 0.55f, 0.55f, 1f);
    [SerializeField] private float pulseSpeed = 6f;

    private Color defaultColor = Color.white;
    private int lastHealth;
    private float hitTimer = 0f;

    private void Start()
    {
        if (planetHealth == null)
        {
            planetHealth =
                GetComponent<PlanetHealth>();
        }

        if (planetRenderer == null)
        {
            Debug.LogError(
                "❌ PlanetDamageFeedback chưa được gán Planet Renderer (AirplaneVisual)!"
            );

            enabled = false;
            return;
        }

        defaultColor =
            planetRenderer.color;

        ShipWear wear = GetComponent<ShipWear>();
        if (wear == null)
            wear = gameObject.AddComponent<ShipWear>();
        wear.Init(planetHealth, planetRenderer);

        lastHealth =
            planetHealth != null
                ? planetHealth.CurrentHealth
                : 0;
    }

    private void Update()
    {
        if (planetHealth == null)
            return;

        int currentHealth =
            planetHealth.CurrentHealth;

        if (currentHealth < lastHealth)
        {
            hitTimer =
                hitFlashDuration;
        }

        lastHealth =
            currentHealth;

        hitTimer -=
            Time.deltaTime;

        planetRenderer.color =
            GetTargetColor(currentHealth);
    }

    private Color GetTargetColor(int currentHealth)
    {
        if (hitTimer > 0f)
            return hitColor;

        float ratio =
            (float)currentHealth /
            Mathf.Max(planetHealth.MaxHealth, 1);

        if (ratio <= lowHealthThreshold &&
            currentHealth > 0)
        {
            float pulse =
                (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;

            return Color.Lerp(
                defaultColor,
                lowHealthColor,
                pulse
            );
        }

        return defaultColor;
    }
}
