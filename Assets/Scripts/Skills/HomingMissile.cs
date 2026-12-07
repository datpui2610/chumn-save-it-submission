using UnityEngine;

public class HomingMissile : MonoBehaviour
{
    public const int Damage = 3;
    public const float LifeTime = 4f;

    private const float Speed = 14f;
    private const float TurnDegreesPerSecond = 300f;
    private const float HitRadius = 0.4f;
    public const float WorldWidth = 2.2f;
    private const float SpriteAngle = 45f;
    private const int SortingOrder = 6;
    private const float HitFlashSize = 3f;
    private const float FadeFlashSize = 1.5f;
    private const float FlashDuration = 0.15f;

    private static readonly Color HitFlashColor = new Color(1f, 0.6f, 0.2f, 1f);

    private Vector2 direction = Vector2.up;
    private LayerMask meteorLayer;
    private MeteorHealth target;
    private float age;

    public static HomingMissile Spawn(Vector3 position, Sprite sprite, LayerMask targetLayer, MeteorHealth firstTarget)
    {
        GameObject go = new GameObject("HomingMissile");

        position.z = 0f;
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = SortingOrder;

        if (sprite != null)
        {
            go.transform.localScale = Vector3.one * WorldWidth / sprite.bounds.size.x;
        }

        go.AddComponent<PixelEmberTrail>().Configure(new Color(0.75f, 0.75f, 0.8f, 0.7f), new Color(0.5f, 0.5f, 0.55f, 0f), 0.3f, 0.25f, SortingOrder - 1);

        HomingMissile missile = go.AddComponent<HomingMissile>();
        missile.meteorLayer = targetLayer;
        missile.target = firstTarget;
        missile.ApplyRotation();

        return missile;
    }

    public static Vector2 TurnTowards(Vector2 current, Vector2 toTarget, float maxDegrees)
    {
        float angle = Mathf.Clamp(Vector2.SignedAngle(current, toTarget), -maxDegrees, maxDegrees) * Mathf.Deg2Rad;
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);

        return new Vector2(current.x * cos - current.y * sin, current.x * sin + current.y * cos).normalized;
    }

    public static bool IsExpired(float age)
    {
        return age >= LifeTime;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        age += dt;

        if (IsExpired(age))
        {
            FlashEffect.Spawn(transform.position, HitFlashColor, FadeFlashSize, FlashDuration);
            Destroy(gameObject);
            return;
        }

        if (target == null)
        {
            target = AutoTarget.FindLowestOnScreen();
        }

        if (target != null)
        {
            direction = TurnTowards(direction, target.transform.position - transform.position, TurnDegreesPerSecond * dt);
            ApplyRotation();
        }

        float moveDistance = Speed * dt;

        RaycastHit2D hit = Physics2D.CircleCast(transform.position, HitRadius, direction, moveDistance, meteorLayer);

        if (hit.collider != null)
        {
            MeteorHealth meteor = hit.collider.GetComponentInParent<MeteorHealth>();

            if (meteor != null && meteor.CurrentHealth > 0)
            {
                meteor.TakeDamage(Damage);
                FlashEffect.Spawn(hit.point, HitFlashColor, HitFlashSize, FlashDuration);
                Destroy(gameObject);
                return;
            }
        }

        transform.position += (Vector3)(direction * moveDistance);
    }

    private void ApplyRotation()
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle - SpriteAngle);
    }
}
