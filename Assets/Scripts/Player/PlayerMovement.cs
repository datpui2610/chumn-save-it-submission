using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f;

    [Header("Jump")]
    public float jumpForce = 18f;
    public int maxJumps = 2;
    [SerializeField] private AudioClip jumpSFX;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Animation")]
    public Animator playerAnimator;

    [Header("Visual")]
    public SpriteRenderer playerVisual;

    private Rigidbody2D rb;
    private Collider2D playerCollider;

    private float moveInput;
    private bool isGrounded;

    private int jumpCount = 0;

    private Camera mainCamera;

    public bool IsGrounded => isGrounded;
    public float MoveInput => moveInput;

    public System.Action<int> OnJumped;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        playerCollider = GetComponent<Collider2D>();

        mainCamera = Camera.main;

        if (playerAnimator == null)
        {
            playerAnimator =
                GetComponentInChildren<Animator>();
        }

        if (playerVisual == null)
        {
            playerVisual =
                GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void Update()
    {
        moveInput =
            Input.GetAxisRaw("Horizontal");

        CheckGround();

        if (ShouldResetJumps(isGrounded, rb.linearVelocityY))
        {
            jumpCount = 0;
        }

        UpdateAnimation();

        UpdateDirection();

        if (Input.GetKeyDown(KeyCode.Space))
        {
            TryJump();
        }
    }

    private void FixedUpdate()
    {
        float currentMoveSpeed =
            moveSpeed;

        if (UpgradeManager.Instance != null)
        {
            currentMoveSpeed =
                UpgradeManager.Instance.GetMoveSpeed();
        }

        rb.linearVelocityX =
            moveInput *
            currentMoveSpeed;

        ClampToScreen();
    }

    private void UpdateAnimation()
    {
        if (playerAnimator == null)
            return;

        playerAnimator.SetFloat(
            "Speed",
            Mathf.Abs(moveInput)
        );

        playerAnimator.SetBool(
            "Grounded",
            isGrounded
        );

        playerAnimator.SetBool(
            "Rising",
            IsRisingPose(rb.linearVelocityY, jumpCount)
        );
    }

    private void UpdateDirection()
    {
        if (playerVisual == null)
            return;

        if (moveInput > 0)
        {
            playerVisual.flipX = false;
        }

        else if (moveInput < 0)
        {
            playerVisual.flipX = true;
        }
    }

    private void CheckGround()
    {
        if (groundCheck == null)
            return;

        isGrounded =
            Physics2D.OverlapCircle(
                groundCheck.position,
                groundCheckRadius,
                groundLayer
            );
    }

    public static bool CanJump(int jumpCount, int maxJumps, float timeScale)
    {
        return jumpCount < maxJumps && timeScale != 0f;
    }

    public static bool ShouldResetJumps(bool isGrounded, float velocityY)
    {
        return isGrounded && velocityY <= 0.01f;
    }

    public static bool IsRisingPose(float velocityY, int jumpCount)
    {
        return velocityY > 0.01f && jumpCount < 2;
    }

    public void TryJump()
    {
        if (!CanJump(jumpCount, maxJumps, Time.timeScale))
            return;

        Jump();

        jumpCount++;

        OnJumped?.Invoke(jumpCount);

        PlayJumpSFX();
    }

    private void PlayJumpSFX()
    {
        if (jumpSFX == null)
            return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(jumpSFX);
        }
    }

    private void Jump()
    {
        rb.linearVelocityY =
            jumpForce;
    }

    private void ClampToScreen()
    {
        if (mainCamera == null ||
            playerCollider == null)
            return;

        float cameraHalfHeight =
            mainCamera.orthographicSize;

        float cameraHalfWidth =
            cameraHalfHeight *
            mainCamera.aspect;

        float cameraMinX =
            mainCamera.transform.position.x -
            cameraHalfWidth;

        float cameraMaxX =
            mainCamera.transform.position.x +
            cameraHalfWidth;

        float playerHalfWidth =
            playerCollider.bounds.extents.x;

        float minX =
            cameraMinX +
            playerHalfWidth;

        float maxX =
            cameraMaxX -
            playerHalfWidth;

        Vector2 position =
            rb.position;

        position.x =
            Mathf.Clamp(
                position.x,
                minX,
                maxX
            );

        rb.position =
            position;
    }
}

