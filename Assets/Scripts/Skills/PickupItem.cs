using UnityEngine;

public enum PickupType
{
    DoubleCoin,
    Repair
}

public class PickupItem : MonoBehaviour
{
    public const float LifeTime = 6f;
    public const float BlinkTime = 2f;
    public const float FallSpeed = 8f;
    private const float BlinkFps = 6f;
    private const int SortingOrder = 10;
    private const int FallbackDiscRadius = 5;

    private static readonly Color DoubleCoinFallback = new Color(1f, 0.85f, 0.2f, 1f);
    private static readonly Color RepairFallback = new Color(0.4f, 1f, 0.5f, 1f);

    public PickupType Type { get; private set; }
    public bool Landed { get; private set; }

    private SpriteRenderer spriteRenderer;
    private ItemDropper owner;
    private float groundY;
    private float age;
    private Collider2D playerCollider;

    public static bool GetBlinkVisible(float age)
    {
        if (age < LifeTime - BlinkTime)
            return true;

        int step = Mathf.FloorToInt(PixelFx.StepTime(age, BlinkFps) * BlinkFps);
        return step % 2 == 0;
    }

    public static PickupItem Spawn(PickupType type, Vector2 position, float groundY, Sprite sprite, ItemDropper owner)
    {
        var go = new GameObject(type == PickupType.DoubleCoin ? "Pickup_DoubleCoin" : "Pickup_Repair");
        go.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = SortingOrder;
        if (sprite != null)
        {
            renderer.sprite = sprite;
        }
        else
        {
            renderer.sprite = PixelFx.Disc(FallbackDiscRadius);
            renderer.color = type == PickupType.DoubleCoin ? DoubleCoinFallback : RepairFallback;
        }

        PickupItem item = go.AddComponent<PickupItem>();
        item.Type = type;
        item.spriteRenderer = renderer;
        item.groundY = groundY;
        item.owner = owner;
        item.SnapIfBelowDeck();
        return item;
    }

    private void Update()
    {
        if (!Landed)
        {
            transform.position += Vector3.down * (FallSpeed * Time.deltaTime);
            SnapIfBelowDeck();
        }
        else
        {
            age += Time.deltaTime;
            spriteRenderer.enabled = GetBlinkVisible(age);

            if (age >= LifeTime)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (TouchesPlayer())
        {
            if (owner != null)
                owner.Apply(Type, transform.position);

            Destroy(gameObject);
        }
    }

    private void SnapIfBelowDeck()
    {
        float bottom = spriteRenderer.bounds.min.y;
        if (bottom > groundY)
            return;

        transform.position += Vector3.up * (groundY - bottom);
        Landed = true;
    }

    private bool TouchesPlayer()
    {
        if (playerCollider == null)
        {
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            if (player == null)
                return false;

            playerCollider = player.GetComponent<Collider2D>();
            if (playerCollider == null)
                return false;
        }

        return playerCollider.enabled && Overlaps2D(playerCollider.bounds, spriteRenderer.bounds);
    }

    public static bool Overlaps2D(Bounds a, Bounds b)
    {
        return a.min.x <= b.max.x && b.min.x <= a.max.x && a.min.y <= b.max.y && b.min.y <= a.max.y;
    }

    private void OnDestroy()
    {
        if (owner != null)
            owner.Forget(this);
    }
}
