using UnityEngine;
using UnityEngine.UI;

public class LowHealthVignette : MonoBehaviour
{
    private const float MinAlpha = 0.15f;
    private const float MaxAlpha = 0.45f;
    private const float PulseSpeed = 6f;

    [SerializeField] private PlanetHealth planetHealth;
    [SerializeField] private Image image;
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;

    public static float GetAlpha(float hpRatio, float time, float lowThreshold)
    {
        if (!HealthBarStyle.IsLow(hpRatio, lowThreshold))
            return 0f;

        float pulse = 0.5f + 0.5f * Mathf.Sin(time * PulseSpeed);
        return MinAlpha + (MaxAlpha - MinAlpha) * pulse;
    }

    private void Start()
    {
        if (planetHealth == null)
            planetHealth = FindAnyObjectByType<PlanetHealth>();
    }

    private void Update()
    {
        if (planetHealth == null || image == null || planetHealth.MaxHealth <= 0)
            return;

        float ratio = (float)planetHealth.CurrentHealth / planetHealth.MaxHealth;

        Color c = image.color;
        c.a = GetAlpha(ratio, Time.unscaledTime, lowThreshold);
        image.color = c;
    }
}
