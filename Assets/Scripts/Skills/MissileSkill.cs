using UnityEngine;

public class MissileSkill : MonoBehaviour
{
    private const float RetargetDelay = 0.1f;

    [SerializeField] private SpriteRenderer planeRenderer;
    [SerializeField] private Sprite missileSprite;
    [SerializeField] private LayerMask meteorLayer;
    [SerializeField] private AudioClip launchSFX;

    private float launchTimer;

    private int Level =>
        ShopCatalog.Instance != null ? ShopCatalog.Instance.GetLevel(ShopItemId.Missile) : 0;

    public static float GetLaunchInterval(int level)
    {
        return 7f - level;
    }

    public static bool ShouldLaunch(int level, float timer, float timeScale, bool hasTarget)
    {
        return level >= 1 && timer <= 0f && timeScale != 0f && hasTarget;
    }

    private void Update()
    {
        int level = Level;

        if (level < 1 || planeRenderer == null)
            return;

        launchTimer = Mathf.Max(0f, launchTimer - Time.deltaTime);

        if (launchTimer > 0f || Time.timeScale == 0f)
            return;

        MeteorHealth target = AutoTarget.FindLowestOnScreen();

        if (ShouldLaunch(level, launchTimer, Time.timeScale, target != null))
        {
            HomingMissile.Spawn(planeRenderer.bounds.center, missileSprite, meteorLayer, target);
            launchTimer = GetLaunchInterval(level);

            if (launchSFX != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(launchSFX);
            }
        }
        else
        {
            launchTimer = RetargetDelay;
        }
    }
}
