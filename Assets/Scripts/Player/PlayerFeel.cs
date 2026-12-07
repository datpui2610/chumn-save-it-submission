using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerFeel : MonoBehaviour
{
    [Header("Squash & Stretch")]
    [SerializeField] private Vector2 jumpStretch = new Vector2(0.65f, 1.45f);
    [SerializeField] private Vector2 doubleJumpStretch = new Vector2(0.75f, 1.3f);
    [SerializeField] private Vector2 landSquash = new Vector2(1.45f, 0.6f);
    [SerializeField] private float jumpStretchDuration = 0.25f;
    [SerializeField] private float landSquashDuration = 0.22f;

    [Header("Run")]
    [SerializeField] private float maxLeanAngle = 12f;
    [SerializeField] private float leanSmooth = 12f;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 14f;

    [Header("Double Jump")]
    [SerializeField] private float flipDuration = 0.3f;
    [SerializeField] private Color jetBurstColor = new Color(1f, 0.55f, 0.15f, 0.9f);
    [SerializeField] private float jetBurstSize = 3f;
    [SerializeField] private float jetBurstDuration = 0.3f;
    [SerializeField] private float jetBurstBackOffset = 0.5f;

    [Header("Dust")]
    [SerializeField] private Color dustColor = new Color(0.8f, 0.8f, 0.85f, 0.85f);
    [SerializeField] private float dustSize = 2f;
    [SerializeField] private float dustDuration = 0.5f;
    [SerializeField] private float runDustInterval = 0.1f;
    [SerializeField] private float dustSideOffset = 0.8f;

    private PlayerMovement movement;
    private Rigidbody2D rb;
    private Transform visual;
    private SpriteRenderer visualRenderer;
    private Transform feet;

    private Vector3 baseScale;
    private Vector3 basePosition;

    private Vector2 squashPeak = Vector2.one;
    private float squashDuration = 1f;
    private float squashTimer = 1f;

    private float currentLean;
    private bool flipping;
    private bool flipFacingLeft;
    private float flipTimer;
    private float bobTimer;
    private float dustTimer;
    private int lastRunDirection;
    private bool wasGrounded = true;

    public static float GetLeanAngle(float moveInput, float maxLean)
    {
        return -Mathf.Clamp(moveInput, -1f, 1f) * maxLean;
    }

    public static float GetFeetCompensation(float scaleY, float halfHeight)
    {
        return -(1f - scaleY) * halfHeight;
    }

    public static Vector2 GetSquashScale(Vector2 peak, float t)
    {
        t = Mathf.Clamp01(t);
        float eased = 1f - (1f - t) * (1f - t);
        return Vector2.Lerp(peak, Vector2.one, eased);
    }

    public static float GetFlipAngle(float t, bool facingLeft)
    {
        t = Mathf.Clamp01(t);
        float eased = 1f - (1f - t) * (1f - t);
        return (facingLeft ? 360f : -360f) * eased;
    }

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();

        visualRenderer = movement.playerVisual != null
            ? movement.playerVisual
            : GetComponentInChildren<SpriteRenderer>();

        if (visualRenderer != null)
        {
            visual = visualRenderer.transform;
            baseScale = visual.localScale;
            basePosition = visual.localPosition;
        }
        else
        {
            Debug.LogWarning("⚠️ PlayerFeel: PlayerMovement chưa có Player Visual → tắt hiệu ứng.");
            enabled = false;
        }

        feet = movement.groundCheck != null ? movement.groundCheck : transform;
    }

    private void OnEnable()
    {
        if (movement != null)
        {
            movement.OnJumped += HandleJumped;
        }
    }

    private void OnDisable()
    {
        if (movement != null)
        {
            movement.OnJumped -= HandleJumped;
        }

        if (visual != null)
        {
            visual.localScale = baseScale;
            visual.localPosition = basePosition;
            visual.localRotation = Quaternion.identity;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        bool active = movement.enabled;
        bool grounded = movement.IsGrounded;
        float input = active ? movement.MoveInput : 0f;
        bool moving = Mathf.Abs(input) > 0.01f;
        bool running = active && grounded && moving;

        if (active && grounded && !wasGrounded && rb != null && rb.linearVelocityY <= 0.01f)
        {
            StartSquash(landSquash, landSquashDuration);
            SpawnDust(-1f);
            SpawnDust(1f);
        }
        wasGrounded = grounded;

        UpdateRunDust(running, input, dt);

        float targetLean = active && moving ? GetLeanAngle(input, maxLeanAngle) : 0f;
        currentLean = Mathf.Lerp(currentLean, targetLean, 1f - Mathf.Exp(-leanSmooth * dt));

        float bobOffset = 0f;
        if (running)
        {
            bobTimer += dt * bobSpeed;
            bobOffset = Mathf.Abs(Mathf.Sin(bobTimer)) * bobHeight;
        }
        else
        {
            bobTimer = 0f;
        }

        squashTimer += dt;
        Vector2 squash = squashTimer < squashDuration
            ? GetSquashScale(squashPeak, squashTimer / squashDuration)
            : Vector2.one;

        ApplyVisual(squash, bobOffset, UpdateFlip(active, grounded, dt));
    }

    private void UpdateRunDust(bool running, float input, float dt)
    {
        int direction = running ? (input > 0f ? 1 : -1) : 0;

        if (direction != 0 && direction != lastRunDirection)
        {
            SpawnDust(-direction);
            dustTimer = 0f;
        }
        lastRunDirection = direction;

        if (direction == 0)
            return;

        dustTimer += dt;
        if (dustTimer >= runDustInterval)
        {
            dustTimer = 0f;
            SpawnDust(-direction);
        }
    }

    private float UpdateFlip(bool active, bool grounded, float dt)
    {
        if (!flipping)
            return 0f;

        bool landed = grounded && rb != null && rb.linearVelocityY <= 0.01f;
        flipTimer += dt;

        if (!active || landed || flipTimer >= flipDuration)
        {
            flipping = false;
            return 0f;
        }

        return GetFlipAngle(flipTimer / flipDuration, flipFacingLeft);
    }

    private void ApplyVisual(Vector2 squash, float bobOffset, float flipAngle)
    {
        visual.localScale = new Vector3(
            baseScale.x * squash.x,
            baseScale.y * squash.y,
            baseScale.z
        );

        float halfHeight = visualRenderer.sprite != null
            ? visualRenderer.sprite.bounds.extents.y * baseScale.y
            : 0f;

        visual.localPosition =
            basePosition +
            new Vector3(0f, GetFeetCompensation(squash.y, halfHeight) + bobOffset, 0f);

        visual.localRotation = Quaternion.Euler(0f, 0f, currentLean + flipAngle);
    }

    private void HandleJumped(int jumpNumber)
    {
        if (jumpNumber <= 1)
        {
            StartSquash(jumpStretch, jumpStretchDuration);
        }
        else
        {
            StartSquash(doubleJumpStretch, jumpStretchDuration);
            SpawnDust(0f);
            StartFlip();
        }
    }

    private void StartFlip()
    {
        flipping = true;
        flipTimer = 0f;
        flipFacingLeft = visualRenderer.flipX;

        Vector3 back = new Vector3(flipFacingLeft ? jetBurstBackOffset : -jetBurstBackOffset, 0f, 0f);
        FlashEffect.Spawn(visual.position + back, jetBurstColor, jetBurstSize, jetBurstDuration);
    }

    private void StartSquash(Vector2 peak, float duration)
    {
        squashPeak = peak;
        squashDuration = Mathf.Max(duration, 0.01f);
        squashTimer = 0f;
    }

    private void SpawnDust(float side)
    {
        Vector3 position = feet.position + new Vector3(side * dustSideOffset, 0f, 0f);

        FlashEffect.Spawn(
            position,
            dustColor,
            dustSize,
            dustDuration
        );
    }
}
