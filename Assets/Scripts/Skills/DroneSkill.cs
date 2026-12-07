using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DroneSkill : MonoBehaviour
{
    public const int Damage = 1;

    private const float BulletSpeed = 25f;
    private const float RetargetDelay = 0.1f;
    public const float WorldWidth = 1.8f;
    private const float FollowSharpness = 6f;
    private const float BobHeight = 0.25f;
    private const float BobSpeed = 3f;
    private const float MuzzleFlashSize = 0.8f;
    private const float MuzzleFlashDuration = 0.06f;

    private static readonly Vector3 HoverOffset = new Vector3(-2f, 2.6f, 0f);
    private static readonly Color MuzzleFlashColor = new Color(0.6f, 0.9f, 1f, 1f);

    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private LayerMask meteorLayer;
    [SerializeField] private Transform followTarget;
    [SerializeField] private AudioClip shootSFX;

    private SpriteRenderer spriteRenderer;
    private float fireTimer;
    private bool wasOwned;

    private int Level =>
        ShopCatalog.Instance != null ? ShopCatalog.Instance.GetLevel(ShopItemId.Drone) : 0;

    public static float GetFireInterval(int level)
    {
        return 1.8f - 0.3f * level;
    }

    public static bool ShouldFire(int level, float timer, float timeScale, bool hasTarget)
    {
        return level >= 1 && timer <= 0f && timeScale != 0f && hasTarget;
    }

    public static Vector2 GetAimDirection(Vector2 from, Vector2 target, Vector2 targetVelocity, float bulletSpeed)
    {
        float flightTime = Vector2.Distance(from, target) / bulletSpeed;
        return (target + targetVelocity * flightTime - from).normalized;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.enabled = false;

        if (spriteRenderer.sprite != null)
        {
            transform.localScale = Vector3.one * WorldWidth / spriteRenderer.sprite.bounds.size.x;
        }
    }

    private void Update()
    {
        int level = Level;
        bool owned = level >= 1;
        spriteRenderer.enabled = owned;

        if (!owned)
            return;

        Follow(!wasOwned);
        wasOwned = true;

        fireTimer = Mathf.Max(0f, fireTimer - Time.deltaTime);

        if (fireTimer > 0f || Time.timeScale == 0f)
            return;

        MeteorHealth target = AutoTarget.FindLowestOnScreen();

        if (ShouldFire(level, fireTimer, Time.timeScale, target != null))
        {
            Fire(target);
            fireTimer = GetFireInterval(level);
        }
        else
        {
            fireTimer = RetargetDelay;
        }
    }

    private void Follow(bool snap)
    {
        if (followTarget == null)
            return;

        Vector3 hover = followTarget.position + HoverOffset + Vector3.up * Mathf.Sin(Time.time * BobSpeed) * BobHeight;
        hover.z = 0f;

        transform.position = snap
            ? hover
            : Vector3.Lerp(transform.position, hover, 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime));
    }

    private void Fire(MeteorHealth target)
    {
        Rigidbody2D targetBody = target.GetComponent<Rigidbody2D>();
        Vector2 targetVelocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
        Vector2 from = transform.position;

        Bullet bullet = Instantiate(bulletPrefab, from, Quaternion.identity);
        bullet.Init(GetAimDirection(from, target.transform.position, targetVelocity, BulletSpeed), BulletSpeed, Damage, meteorLayer);

        FlashEffect.Spawn(from, MuzzleFlashColor, MuzzleFlashSize, MuzzleFlashDuration);

        if (shootSFX != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(shootSFX);
        }
    }
}
