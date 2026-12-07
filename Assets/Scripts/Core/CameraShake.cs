using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;

    [Header("Shake")]
    public float duration = 0.15f;
    public float magnitude = 0.18f;

    private Vector3 originalPos;
    private Coroutine shakeRoutine;

    private void Awake()
    {
        Instance = this;

        originalPos =
            transform.localPosition;
    }

    public void SetBasePosition(Vector3 localPosition)
    {
        originalPos = localPosition;
        transform.localPosition = localPosition;
    }

    public void Shake()
    {
        Shake(
            duration,
            magnitude
        );
    }

    public void Shake(
        float shakeDuration,
        float shakeMagnitude
    )
    {
        if (!GameSettings.CameraShakeEnabled)
            return;

        if (shakeRoutine != null)
        {
            StopCoroutine(
                shakeRoutine
            );
        }

        shakeRoutine =
            StartCoroutine(
                ShakeRoutine(
                    shakeDuration,
                    shakeMagnitude
                )
            );
    }

    private IEnumerator ShakeRoutine(
        float shakeDuration,
        float shakeMagnitude
    )
    {
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float x =
                Random.Range(
                    -1f,
                    1f
                ) * shakeMagnitude;

            float y =
                Random.Range(
                    -1f,
                    1f
                ) * shakeMagnitude;

            transform.localPosition =
                originalPos +
                new Vector3(
                    x,
                    y,
                    0f
                );

            elapsed +=
                Time.unscaledDeltaTime;

            yield return null;
        }

        transform.localPosition =
            originalPos;

        shakeRoutine = null;
    }

    public void StopShake()
    {
        if (shakeRoutine != null)
        {
            StopCoroutine(
                shakeRoutine
            );

            shakeRoutine = null;
        }

        transform.localPosition =
            originalPos;
    }
}