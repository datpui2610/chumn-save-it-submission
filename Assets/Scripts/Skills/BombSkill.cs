using UnityEngine;

public class BombSkill : ActiveSkill
{
    public const string FlashName = "BombFlash";

    private const float FlashDuration = 0.35f;
    private const float ShakeDuration = 0.3f;
    private const float ShakeMagnitude = 0.5f;

    private static readonly int[] BossDamageByLevel = { 5, 8, 12 };
    private static readonly Color FlashColor = new Color(1f, 0.95f, 0.8f, 0.7f);

    [SerializeField] private AudioClip activateSFX;

    protected override ShopItemId ItemId => ShopItemId.Bomb;

    public override bool IsActive => false;

    public static float GetCooldown(int level)
    {
        return 45f - 5f * level;
    }

    public static int GetBossDamage(int level)
    {
        return level < 1 ? 0 : BossDamageByLevel[Mathf.Min(level, BossDamageByLevel.Length) - 1];
    }

    public static bool CanActivate(int level, float cooldownRemaining, float timeScale)
    {
        return level >= 1 && cooldownRemaining <= 0f && timeScale != 0f;
    }

    public static bool IsOnScreen(Vector2 point, float radius, Vector2 cameraCenter, Vector2 halfSize)
    {
        return Mathf.Abs(point.x - cameraCenter.x) <= halfSize.x + radius
            && Mathf.Abs(point.y - cameraCenter.y) <= halfSize.y + radius;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            TryActivate();
        }

        if (cooldownRemaining > 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
        }
    }

    public bool TryActivate()
    {
        int level = Level;
        Camera view = Camera.main;

        if (view == null || !CanActivate(level, cooldownRemaining, Time.timeScale))
            return false;

        cooldownTotal = GetCooldown(level);
        cooldownRemaining = cooldownTotal;

        HitMeteorsOnScreen(view, GetBossDamage(level));

        ScreenOverlay.Flash(FlashName, FlashColor, FlashDuration);

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(ShakeDuration, ShakeMagnitude);
        }

        if (activateSFX != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(activateSFX);
        }

        return true;
    }

    private static void HitMeteorsOnScreen(Camera view, int bossDamage)
    {
        Vector2 center = view.transform.position;
        var halfSize = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);

        foreach (MeteorHealth meteor in FindObjectsByType<MeteorHealth>())
        {
            if (!IsOnScreen(meteor.transform.position, ShieldSkill.GetMeteorRadius(meteor), center, halfSize))
                continue;

            meteor.TakeDamage(meteor.IsBoss ? bossDamage : meteor.CurrentHealth);
        }
    }
}
