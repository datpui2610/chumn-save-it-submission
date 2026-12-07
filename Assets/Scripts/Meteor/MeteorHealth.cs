using UnityEngine;
using System.Collections;

public class MeteorHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 3;

    [Header("Death Effect")]
    public GameObject explosionPrefab;

    [Header("Impact")]
    public int impactDamage = 1;
    public GameObject impactPrefab;

    [Header("Impact SFX")]
    public AudioClip impactSFX;

    [Header("Destroy SFX")]
    [SerializeField] private AudioClip destroySFX;

    public const int BossBurstCount = 8;
    private const float BossBurstRadiusOfSize = 0.6f;
    private const float BossFlashSize = 12f;
    private const float BossFlashDuration = 0.35f;
    private const float BossShakeDuration = 0.5f;
    private const float BossShakeMagnitude = 0.6f;
    private static readonly Color BossFlashColor = new Color(1f, 0.8f, 0.4f, 0.9f);

    [Header("Hit Feedback")]
    public float hitFlashDuration = 0.08f;
    public float hitScaleMultiplier = 1.12f;

    [Header("Floating Text")]
    [SerializeField] private bool showDamageText = true;
    [SerializeField] private bool showCoinText = true;
    [SerializeField] private Color damageTextColor = Color.white;
    [SerializeField] private Color coinTextColor = new Color(1f, 0.85f, 0.2f, 1f);

    private int currentHealth;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private Collider2D meteorCollider;
    private MeteorMovement meteorMovement;
    private MeteorType meteorType;

    private Vector3 originalScale;

    private bool isDead = false;

    public const float FallThroughMargin = 3f;
    private Coroutine hitCoroutine;

    public System.Action<MeteorHealth> OnMeteorDestroyed;

    public static event System.Action<MeteorHealth> OnAnyKilled;
    public static event System.Action<MeteorHealth> OnAnyImpact;

    public int CurrentHealth => currentHealth;

    public bool IsBoss =>
        meteorType != null &&
        meteorType.meteorType == MeteorType.Type.Boss;

    public static Vector2 GetBossBurstOffset(int index, int count, float radius)
    {
        if (index <= 0 || count <= 1)
            return Vector2.zero;

        float angle = (index - 1) * Mathf.PI * 2f / (count - 1) + Mathf.PI * 0.5f;
        float distance = index % 2 == 1 ? radius : radius * 0.55f;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    private void Awake()
    {
        spriteRenderer =
            GetComponent<SpriteRenderer>();

        rb =
            GetComponent<Rigidbody2D>();

        meteorCollider =
            GetComponent<Collider2D>();

        meteorMovement =
            GetComponent<MeteorMovement>();

        meteorType =
            GetComponent<MeteorType>();

        originalScale =
            transform.localScale;

        SetupStats();
    }

    public void SetupStats()
    {
        currentHealth =
            Mathf.Max(
                maxHealth,
                1
            );

        isDead = false;

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }

        if (meteorCollider != null)
        {
            meteorCollider.enabled = true;
        }

        if (rb != null)
        {
            rb.simulated = true;
        }

        transform.localScale =
            originalScale;
    }

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        damage =
            Mathf.Max(
                damage,
                0
            );

        currentHealth -= damage;

        currentHealth =
            Mathf.Max(
                currentHealth,
                0
            );

        if (showDamageText &&
            damage > 0)
        {
            FloatingText.Spawn(
                damage.ToString(),
                transform.position + Vector3.up,
                damageTextColor
            );
        }

        if (hitCoroutine != null)
        {
            StopCoroutine(
                hitCoroutine
            );
        }

        hitCoroutine =
            StartCoroutine(
                HitEffect()
            );

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator HitEffect()
    {
        transform.localScale =
            originalScale *
            hitScaleMultiplier;

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled =
                false;

            yield return new WaitForSeconds(
                hitFlashDuration
            );

            if (!isDead)
            {
                spriteRenderer.enabled =
                    true;
            }
        }
        else
        {
            yield return new WaitForSeconds(
                hitFlashDuration
            );
        }

        if (!isDead)
        {
            transform.localScale =
                originalScale;
        }

        hitCoroutine = null;
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        DisableMeteorPhysics();

        OnAnyKilled?.Invoke(this);

        GiveCoinReward();

        if (CameraShake.Instance != null)
        {
            if (IsBoss)
            {
                CameraShake.Instance.Shake(
                    BossShakeDuration,
                    BossShakeMagnitude
                );
            }
            else
            {
                CameraShake.Instance.Shake();
            }
        }

        if (destroySFX != null &&
            AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                destroySFX
            );
        }

        OnMeteorDestroyed?.Invoke(
            this
        );

        if (explosionPrefab != null)
        {
            GameObject explosion =
                Instantiate(
                    explosionPrefab,
                    transform.position,
                    Quaternion.identity
                );

            EffectCleanup.DestroyWhenFinished(explosion);

            if (IsBoss)
            {
                SpawnBossExtraEffects();
            }
        }

        Destroy(
            gameObject
        );
    }

    public void BlockedByShield()
    {
        if (isDead)
            return;

        isDead = true;

        DisableMeteorPhysics();

        OnMeteorDestroyed?.Invoke(
            this
        );

        if (explosionPrefab != null)
        {
            EffectCleanup.DestroyWhenFinished(
                Instantiate(
                    explosionPrefab,
                    transform.position,
                    Quaternion.identity
                )
            );
        }

        Destroy(
            gameObject
        );
    }

    private void SpawnBossExtraEffects()
    {
        float radius = spriteRenderer != null
            ? Mathf.Min(spriteRenderer.bounds.extents.x, spriteRenderer.bounds.extents.y) * BossBurstRadiusOfSize
            : 1.5f;

        for (int i = 1; i < BossBurstCount; i++)
        {
            Vector3 offset = GetBossBurstOffset(i, BossBurstCount, radius);

            GameObject extra =
                Instantiate(
                    explosionPrefab,
                    transform.position + offset,
                    Quaternion.identity
                );

            EffectCleanup.DestroyWhenFinished(extra);
        }

        FlashEffect.Spawn(
            transform.position,
            BossFlashColor,
            BossFlashSize,
            BossFlashDuration
        );
    }

    private void GiveCoinReward()
    {
        if (CoinManager.Instance == null)
        {
            Debug.LogWarning(
                "⚠️ Không tìm thấy CoinManager!"
            );

            return;
        }

        if (meteorType == null)
        {
            meteorType =
                GetComponent<MeteorType>();
        }

        if (meteorType == null)
        {
            Debug.LogWarning(
                "⚠️ Meteor không có MeteorType!"
            );

            return;
        }

        int reward =
            GetCoinReward(
                meteorType.meteorType
            );

        int coinBonusLevel =
            ShopCatalog.Instance != null
                ? ShopCatalog.Instance.GetLevel(ShopItemId.CoinBonus)
                : 0;

        reward =
            ShipPassives.ApplyCoinBonus(
                reward,
                coinBonusLevel
            );

        float comboMultiplier = ComboTracker.Instance != null ? ComboTracker.Instance.Multiplier : 1f;
        float doubleFactor = CoinDoubler.Instance != null ? CoinDoubler.Instance.Factor : 1f;

        reward =
            ComboTracker.ApplyMultipliers(
                reward,
                comboMultiplier,
                doubleFactor
            );

        CoinManager.Instance.AddCoins(
            reward
        );

        CoinFlyEffect.Spawn(
            transform.position,
            reward
        );

        if (showCoinText &&
            reward > 0)
        {
            FloatingText.Spawn(
                "+" + reward,
                transform.position + Vector3.up * 2.5f,
                coinTextColor,
                16f
            );
        }
    }

    public static int GetCoinReward(MeteorType.Type type)
    {
        switch (type)
        {
            case MeteorType.Type.Small:
                return 5;

            case MeteorType.Type.Normal:
                return 10;

            case MeteorType.Type.Big:
                return 20;

            case MeteorType.Type.Boss:
                return 100;

            default:
                return 0;
        }
    }

    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        if (isDead)
            return;

        if (!collision.gameObject.CompareTag(
            "Ground"
        ))
        {
            return;
        }

        HitShip();
    }

    public static bool HasFallenThrough(float meteorY, float groundTopY)
    {
        return meteorY < groundTopY - FallThroughMargin;
    }

    private bool groundSearched;
    private Collider2D groundCollider;

    private void FixedUpdate()
    {
        if (isDead)
            return;

        if (!groundSearched)
        {
            groundSearched = true;
            GameObject ground = GameObject.FindWithTag("Ground");
            groundCollider = ground != null ? ground.GetComponent<Collider2D>() : null;
        }

        if (groundCollider != null && HasFallenThrough(transform.position.y, groundCollider.bounds.max.y))
            HitShip();
    }

    private void HitShip()
    {
        isDead = true;

        if (meteorMovement != null)
        {
            meteorMovement.StopRotation();
        }

        DisableMeteorPhysics();

        Impact();

        OnAnyImpact?.Invoke(this);

        OnMeteorDestroyed?.Invoke(
            this
        );

        Destroy(
            gameObject
        );
    }

    private void Impact()
    {
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake();
        }

        if (impactSFX != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(
                    impactSFX
                );
            }
            else
            {
                Debug.LogWarning(
                    "⚠️ Không tìm thấy AudioManager!"
                );
            }
        }

        if (impactPrefab != null)
        {
            EffectCleanup.DestroyWhenFinished(
                Instantiate(
                    impactPrefab,
                    transform.position,
                    Quaternion.identity
                )
            );
        }

        PlanetHealth planet =
            FindAnyObjectByType<PlanetHealth>();

        if (planet != null)
        {
            planet.TakeDamage(
                impactDamage
            );
        }
        else
        {
            Debug.LogWarning(
                "⚠️ Không tìm thấy PlanetHealth trong Scene!"
            );
        }
    }

    private void DisableMeteorPhysics()
    {
        if (meteorCollider != null)
        {
            meteorCollider.enabled =
                false;
        }

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.angularVelocity =
                0f;

            rb.simulated =
                false;
        }
    }
}
