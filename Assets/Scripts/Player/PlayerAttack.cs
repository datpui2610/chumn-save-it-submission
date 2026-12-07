using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class PlayerAttack : MonoBehaviour
{
    public const int AttackMouseButton = 0;

    [Header("Attack Point")]
    public Transform attackPoint;
    public float attackRadius = 1f;
    public LayerMask meteorLayer;

    [Header("Target Lock")]
    public float targetLockRadius = 5f;

    [Header("Meteor Approach")]
    public float approachDistance = 1.2f;
    public float approachSpeed = 50f;
    public float attackHoldTime = 0.12f;

    [Header("Weapon")]
    public Transform weaponDirection;
    public Animator weaponAnimator;

    [Header("Player Animation")]
    public Animator playerAnimator;

    [Header("Attack Effect")]
    public GameObject attackEffectPrefab;

    [Header("Slash Effect (dùng khi chưa gán Attack Effect Prefab)")]
    [SerializeField] private Color slashColor = new Color(0.75f, 0.95f, 1f, 1f);
    [SerializeField] private float slashSize = 3f;
    [SerializeField] private float slashDuration = 0.15f;

    [Header("Attack SFX")]
    public AudioClip attackSFX;

    [Header("Hit Stop")]
    [SerializeField] private float hitStopDuration = 0.05f;
    [SerializeField] private float hitStopTimeScale = 0.05f;

    [Header("Attack Timing")]
    public float hitDelay = 0.12f;
    public float attackCooldown = 0.25f;

    private bool canAttack = true;

    private GameManager gameManager;
    private Rigidbody2D playerRb;
    private PlayerMovement playerMovement;

    private MeteorHealth lockedMeteor;

    private Vector3 originalPosition;

    private Coroutine attackCoroutine;

    private SpriteRenderer playerSpriteRenderer;

    private void Start()
    {
        gameManager =
            FindAnyObjectByType<GameManager>();

        playerRb =
            GetComponent<Rigidbody2D>();

        playerMovement =
            GetComponent<PlayerMovement>();

        if (playerAnimator != null)
        {
            playerSpriteRenderer =
                playerAnimator.GetComponent<SpriteRenderer>();
        }

        if (playerSpriteRenderer == null)
        {
            playerSpriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void Update()
    {
        bool isPlaying =
            gameManager == null ||
            gameManager.IsPlaying();

        bool pointerOverUi =
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject();

        if (ShouldAttack(isPlaying, Time.timeScale, pointerOverUi, Input.GetMouseButtonDown(AttackMouseButton)))
        {
            Attack();
        }
    }

    public static bool ShouldAttack(bool isPlaying, float timeScale, bool pointerOverUi, bool mousePressed)
    {
        return isPlaying &&
               timeScale != 0f &&
               !pointerOverUi &&
               mousePressed;
    }

    public bool IsAttacking => attackCoroutine != null;

    public void Attack()
    {
        if (!canAttack)
            return;

        if (playerRb == null)
        {
            Debug.LogError(
                "❌ Player chưa có Rigidbody2D!"
            );

            return;
        }

        if (weaponAnimator == null)
        {
            Debug.LogError(
                "❌ Weapon Animator chưa được gán!"
            );

            return;
        }

        lockedMeteor =
            FindNearestMeteor();

        canAttack = false;

        originalPosition =
            transform.position;

        PlayAttackAnimation();

        PlayAttackSFX();

        if (lockedMeteor == null)
        {
            attackCoroutine =
                StartCoroutine(
                    AttackWithoutMeteor()
                );

            return;
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        attackCoroutine =
            StartCoroutine(
                AttackRoutine()
            );
    }

    private void PlayAttackAnimation()
    {
        weaponAnimator.ResetTrigger(
            "Attack"
        );

        weaponAnimator.SetTrigger(
            "Attack"
        );

        if (playerAnimator != null)
        {
            playerAnimator.ResetTrigger(
                "Attack"
            );

            playerAnimator.SetTrigger(
                "Attack"
            );
        }
    }

    private void PlayAttackSFX()
    {
        if (attackSFX == null)
            return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                attackSFX
            );
        }
    }

    private MeteorHealth FindNearestMeteor()
    {
        Collider2D[] hits =
            Physics2D.OverlapCircleAll(
                transform.position,
                targetLockRadius,
                meteorLayer
            );

        if (hits == null ||
            hits.Length == 0)
        {
            return null;
        }

        MeteorHealth nearestMeteor =
            null;

        float nearestDistance =
            Mathf.Infinity;

        HashSet<MeteorHealth> checkedMeteors =
            new HashSet<MeteorHealth>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;

            MeteorHealth meteor =
                hit.GetComponentInParent<MeteorHealth>();

            if (meteor == null)
                continue;

            if (checkedMeteors.Contains(
                meteor
            ))
            {
                continue;
            }

            checkedMeteors.Add(
                meteor
            );

            if (meteor.CurrentHealth <= 0)
                continue;

            float distance =
                Vector2.Distance(
                    transform.position,
                    meteor.transform.position
                );

            if (distance < nearestDistance)
            {
                nearestDistance =
                    distance;

                nearestMeteor =
                    meteor;
            }
        }

        return nearestMeteor;
    }

    private IEnumerator AttackWithoutMeteor()
    {
        yield return new WaitForSeconds(
            attackHoldTime
        );

        EndAttack();
    }

    private IEnumerator AttackRoutine()
    {
        if (lockedMeteor == null)
        {
            EndAttack();
            yield break;
        }

        Vector3 meteorPosition =
            lockedMeteor.transform.position;

        Vector3 direction =
            transform.position -
            meteorPosition;

        if (direction.sqrMagnitude < 0.01f)
        {
            direction =
                Vector3.down;
        }

        direction.Normalize();

        Vector3 targetPosition =
            meteorPosition +
            direction *
            approachDistance;

        while (
            lockedMeteor != null &&
            Vector2.Distance(
                playerRb.position,
                targetPosition
            ) > 0.05f
        )
        {
            Vector2 nextPosition =
                Vector2.MoveTowards(
                    playerRb.position,
                    targetPosition,
                    approachSpeed *
                    Time.fixedDeltaTime
                );

            playerRb.MovePosition(
                nextPosition
            );

            yield return new WaitForFixedUpdate();
        }

        if (lockedMeteor == null)
        {
            EndAttack();
            yield break;
        }

        playerRb.linearVelocity =
            Vector2.zero;

        playerRb.position =
            targetPosition;

        yield return new WaitForSeconds(
            hitDelay
        );

        if (lockedMeteor == null)
        {
            EndAttack();
            yield break;
        }

        if (lockedMeteor.CurrentHealth <= 0)
        {
            EndAttack();
            yield break;
        }

        if (attackEffectPrefab != null)
        {
            EffectCleanup.DestroyWhenFinished(
                Instantiate(
                    attackEffectPrefab,
                    lockedMeteor.transform.position,
                    Quaternion.identity
                )
            );
        }
        else
        {
            SlashEffect.Spawn(
                lockedMeteor.transform.position,
                lockedMeteor.transform.position - transform.position,
                slashColor,
                slashSize,
                slashDuration
            );
        }

        int damage =
            1;

        if (UpgradeManager.Instance != null)
        {
            damage =
                UpgradeManager.Instance.GetAttackDamage();
        }

        lockedMeteor.TakeDamage(
            damage
        );

        StartCoroutine(
            HitStop()
        );

        yield return new WaitForSeconds(
            attackHoldTime
        );

        if (playerRb != null)
        {
            playerRb.linearVelocity =
                Vector2.zero;

            playerRb.MovePosition(
                originalPosition
            );
        }

        EndAttack();
    }

    private IEnumerator HitStop()
    {
        if (hitStopDuration <= 0f ||
            Time.timeScale != 1f)
        {
            yield break;
        }

        Time.timeScale =
            hitStopTimeScale;

        yield return new WaitForSecondsRealtime(
            hitStopDuration
        );

        if (Mathf.Approximately(
            Time.timeScale,
            hitStopTimeScale
        ))
        {
            Time.timeScale =
                1f;
        }
    }

    private void OnDisable()
    {
        if (Mathf.Approximately(
            Time.timeScale,
            hitStopTimeScale
        ))
        {
            Time.timeScale =
                1f;
        }
    }

    private void EndAttack()
    {
        lockedMeteor =
            null;

        if (playerMovement != null)
        {
            playerMovement.enabled =
                true;
        }

        attackCoroutine =
            null;

        StartCoroutine(
            AttackCooldown()
        );
    }

    private IEnumerator AttackCooldown()
    {
        float cooldown =
            attackCooldown;

        if (UpgradeManager.Instance != null)
        {
            cooldown =
                UpgradeManager.Instance.GetAttackCooldown();
        }

        yield return new WaitForSeconds(
            cooldown
        );

        canAttack =
            true;
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.DrawWireSphere(
                attackPoint.position,
                attackRadius
            );
        }

        Gizmos.DrawWireSphere(
            transform.position,
            targetLockRadius
        );
    }
}
