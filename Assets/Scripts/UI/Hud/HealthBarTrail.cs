using UnityEngine;
using UnityEngine.UI;

public class HealthBarTrail : MonoBehaviour
{
    [SerializeField] private Image trail;

    private float lastRatio = -1f;
    private float delayLeft;

    public void SetRatio(float ratio)
    {
        if (trail == null)
            return;

        if (lastRatio < 0f)
        {
            Snap(ratio);
            return;
        }

        if (ratio < lastRatio)
        {
            delayLeft = HealthBarStyle.TrailDelay;
        }

        lastRatio = ratio;

        if (delayLeft > 0f)
        {
            delayLeft -= Time.unscaledDeltaTime;
            if (ratio < trail.fillAmount)
                return;
        }

        trail.fillAmount = HealthBarStyle.MoveTrail(trail.fillAmount, ratio, HealthBarStyle.TrailSpeed, Time.unscaledDeltaTime);
    }

    public void Snap(float ratio)
    {
        lastRatio = ratio;
        delayLeft = 0f;
        if (trail != null) trail.fillAmount = ratio;
    }
}
