using UnityEngine;

public class SlowTimeSkill : ActiveSkill
{
    public const float SlowFactor = 0.5f;
    public const string TintName = "SlowTint";

    private const float TintAlpha = 0.2f;
    private const float TintFadeIn = 0.2f;
    private const float TintFadeOut = 0.3f;

    private static readonly Color TintColor = new Color(0.1f, 0.3f, 0.75f, 1f);

    [SerializeField] private AudioClip activateSFX;

    private float activeTimer;
    private ScreenOverlay tint;

    protected override ShopItemId ItemId => ShopItemId.SlowTime;

    public override bool IsActive => activeTimer > 0f;

    public static float GetDuration(int level)
    {
        return 2f + level;
    }

    public static float GetCooldown(int level)
    {
        return 34f - 4f * level;
    }

    public static bool CanActivate(int level, bool isActive, float cooldownRemaining, float timeScale)
    {
        return level >= 1 && !isActive && cooldownRemaining <= 0f && timeScale != 0f;
    }

    private void OnDisable()
    {
        MeteorMovement.SpeedFactor = 1f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            TryActivate();
        }

        float dt = Time.deltaTime;

        if (IsActive)
        {
            activeTimer -= dt;

            if (activeTimer <= 0f)
            {
                Deactivate();
            }
        }
        else if (cooldownRemaining > 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
        }
    }

    public bool TryActivate()
    {
        if (!CanActivate(Level, IsActive, cooldownRemaining, Time.timeScale))
            return false;

        activeTimer = GetDuration(Level);
        MeteorMovement.SpeedFactor = SlowFactor;

        if (tint == null)
        {
            tint = ScreenOverlay.Create(TintName, TintColor);
        }

        tint.FadeTo(TintAlpha, TintFadeIn);

        if (activateSFX != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(activateSFX);
        }

        return true;
    }

    private void Deactivate()
    {
        activeTimer = 0f;
        cooldownTotal = GetCooldown(Level);
        cooldownRemaining = cooldownTotal;
        MeteorMovement.SpeedFactor = 1f;

        if (tint != null)
        {
            tint.FadeTo(0f, TintFadeOut);
        }
    }
}
