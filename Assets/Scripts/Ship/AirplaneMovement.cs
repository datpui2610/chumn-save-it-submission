using UnityEngine;

public class AirplaneMovement : MonoBehaviour
{
    [Header("Flying Shake")]
    public float shakeAmount = 0.025f;
    public float shakeSpeed = 8f;

    [Header("Flying Rotation")]
    public float rotationAmount = 1.2f;
    public float rotationSpeed = 1.2f;

    private Vector3 startPosition;
    private Quaternion startRotation;

    private void Start()
    {
        startPosition =
            transform.localPosition;

        startRotation =
            transform.localRotation;
    }

    private void Update()
    {
        float shakeX =
            Mathf.Sin(
                Time.time * shakeSpeed
            ) * shakeAmount;

        float shakeY =
            Mathf.Cos(
                Time.time * shakeSpeed * 1.15f
            ) * shakeAmount;

        transform.localPosition =
            startPosition +
            new Vector3(
                shakeX,
                shakeY,
                0f
            );

        float rotation =
            Mathf.Sin(
                Time.time * rotationSpeed
            ) * rotationAmount;

        transform.localRotation =
            startRotation *
            Quaternion.Euler(
                0f,
                0f,
                rotation
            );
    }
}
