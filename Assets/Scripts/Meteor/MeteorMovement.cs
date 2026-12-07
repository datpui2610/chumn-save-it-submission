using UnityEngine;

public class MeteorMovement : MonoBehaviour
{
    [Header("Base Speed")]
    public float baseFallSpeed = 3f;

    [Header("Rotation")]
    public float smallRotationSpeed = 240f;
    public float normalRotationSpeed = 180f;
    public float bigRotationSpeed = 120f;
    [SerializeField] private float bossRotationSpeed = 40f;

    public static float SpeedFactor { get; set; } = 1f;

    public float WindRatio { get; private set; }

    public float SpeedBonus { get; private set; } = 1f;

    private MeteorType meteorType;
    private Rigidbody2D rb;

    private float currentSpeed;
    private float rotationSpeed;

    private bool hasImpacted = false;

    private void Awake()
    {
        meteorType =
            GetComponent<MeteorType>();

        rb =
            GetComponent<Rigidbody2D>();

        currentSpeed =
            baseFallSpeed;

        SetRotationSpeed();

        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.constraints =
                RigidbodyConstraints2D.None;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;
        }
    }

    public void SetupSpeed()
    {
        if (meteorType == null)
        {
            currentSpeed =
                baseFallSpeed;

            SetRotationSpeed();

            return;
        }

        currentSpeed =
            baseFallSpeed *
            meteorType.speedMultiplier;

        SetRotationSpeed();
    }

    public void SetWind(float windRatio)
    {
        WindRatio = windRatio;
    }

    public void SetSpeedBonus(float multiplier)
    {
        currentSpeed = currentSpeed / SpeedBonus * multiplier;
        SpeedBonus = multiplier;
    }

    private void SetRotationSpeed()
    {
        if (meteorType == null)
        {
            rotationSpeed =
                normalRotationSpeed;

            return;
        }

        switch (meteorType.meteorType)
        {
            case MeteorType.Type.Small:

                rotationSpeed =
                    smallRotationSpeed;

                break;

            case MeteorType.Type.Normal:

                rotationSpeed =
                    normalRotationSpeed;

                break;

            case MeteorType.Type.Big:

                rotationSpeed =
                    bigRotationSpeed;

                break;

            case MeteorType.Type.Boss:

                rotationSpeed =
                    bossRotationSpeed;

                break;

            default:

                rotationSpeed =
                    normalRotationSpeed;

                break;
        }

        if (Random.value < 0.5f)
        {
            rotationSpeed *= -1f;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        if (hasImpacted)
            return;

        rb.linearVelocity =
            new Vector2(
                currentSpeed * WindRatio * SpeedFactor,
                -currentSpeed * SpeedFactor
            );

        rb.angularVelocity =
            rotationSpeed * SpeedFactor;
    }

    public void StopRotation()
    {
        hasImpacted = true;

        if (rb == null)
            return;

        rb.angularVelocity = 0f;
    }
}
