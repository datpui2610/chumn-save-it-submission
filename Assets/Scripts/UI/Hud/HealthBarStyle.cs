using UnityEngine;

public static class HealthBarStyle
{
    public static readonly Color ShipFillColor = new Color32(0xFF, 0x3B, 0x3B, 0xFF);

    public const float TrailDelay = 0.4f;
    public const float TrailSpeed = 0.8f;
    public const float IntroDuration = 0.4f;

    public static bool IsLow(float ratio, float lowThreshold)
    {
        return ratio <= lowThreshold;
    }

    public static float MoveTrail(float trail, float fill, float speed, float deltaTime)
    {
        if (fill >= trail)
            return fill;

        return Mathf.Max(fill, trail - speed * deltaTime);
    }

    public static float GetIntroWidth(float elapsed, float duration)
    {
        float t = Mathf.Clamp01(elapsed / duration);
        return 1f - (1f - t) * (1f - t);
    }
}
