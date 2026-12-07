using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("Bullet")]
    [SerializeField] private float hitRadius = 0.3f;
    [SerializeField] private float lifeTime = 3f;

    [Header("Hit Spark")]
    [SerializeField] private Color hitSparkColor = new Color(1f, 0.55f, 0.15f, 1f);
    [SerializeField] private float hitSparkSize = 1.6f;

    private Vector2 direction;
    private float speed;
    private int damage;
    private LayerMask meteorLayer;

    private bool hasHit = false;

    public Vector2 Direction => direction;
    public int Damage => damage;

    public void Init(
        Vector2 moveDirection,
        float moveSpeed,
        int bulletDamage,
        LayerMask targetLayer
    )
    {
        direction =
            moveDirection.normalized;

        speed =
            moveSpeed;

        damage =
            bulletDamage;

        meteorLayer =
            targetLayer;

        float angle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);

        Destroy(
            gameObject,
            lifeTime
        );
    }

    private void Update()
    {
        if (hasHit)
            return;

        float moveDistance =
            speed *
            Time.deltaTime;

        RaycastHit2D hit =
            Physics2D.CircleCast(
                transform.position,
                hitRadius,
                direction,
                moveDistance,
                meteorLayer
            );

        if (hit.collider != null)
        {
            MeteorHealth meteor =
                hit.collider.GetComponentInParent<MeteorHealth>();

            if (meteor != null &&
                meteor.CurrentHealth > 0)
            {
                hasHit = true;

                meteor.TakeDamage(
                    damage
                );

                FlashEffect.Spawn(
                    hit.point,
                    hitSparkColor,
                    hitSparkSize,
                    0.1f
                );

                Destroy(
                    gameObject
                );

                return;
            }
        }

        transform.position +=
            (Vector3)(direction * moveDistance);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            hitRadius
        );
    }
}
