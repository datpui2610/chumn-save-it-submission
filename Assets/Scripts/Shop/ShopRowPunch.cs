using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ShopRowPunch : MonoBehaviour
{
    public const float Duration = 0.15f;
    public const float PeakScale = 1.06f;
    public const float FlashAlpha = 0.35f;

    [SerializeField] private Button button;
    [SerializeField] private Image flash;

    private Coroutine routine;

    private void Awake()
    {
        if (button != null)
        {
            button.onClick.AddListener(Play);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Play);
        }
    }

    private void OnDisable()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        Apply(Duration);
    }

    public void Play()
    {
        if (!isActiveAndEnabled)
            return;

        if (routine != null)
        {
            StopCoroutine(routine);
        }

        routine = StartCoroutine(PunchRoutine());
    }

    private IEnumerator PunchRoutine()
    {
        for (float t = 0f; t < Duration; t += Time.unscaledDeltaTime)
        {
            Apply(t);
            yield return null;
        }

        Apply(Duration);
        routine = null;
    }

    private void Apply(float t)
    {
        transform.localScale = Vector3.one * GetPunchScale(t, Duration);

        if (flash != null)
        {
            Color color = flash.color;
            color.a = t >= Duration ? 0f : GetFlashAlpha(t, Duration);
            flash.color = color;
        }
    }

    public static float GetPunchScale(float t, float duration)
    {
        if (t <= 0f || t >= duration)
            return 1f;

        return 1f + (PeakScale - 1f) * Mathf.Sin(Mathf.PI * t / duration);
    }

    public static float GetFlashAlpha(float t, float duration)
    {
        return FlashAlpha * (1f - Mathf.Clamp01(t / duration));
    }
}
