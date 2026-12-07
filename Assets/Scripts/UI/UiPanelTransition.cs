using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UiPanelTransition : MonoBehaviour
{
    public const float OpenDuration = 0.25f;
    public const float BackdropDuration = 0.15f;
    public const float CloseDuration = 0.12f;
    public const float StartScale = 0.9f;
    public const float CloseScale = 0.95f;

    [SerializeField] private RectTransform content;
    [SerializeField] private CanvasGroup backdrop;

    private CanvasGroup group;

    public bool IsHiding { get; private set; }

    private Transform Content => content != null ? content : transform;

    public static float GetOpenScale(float elapsed)
    {
        float x = Mathf.Clamp01(elapsed / OpenDuration);
        return StartScale + (1f - StartScale) * EaseOutBack(x);
    }

    public static float GetCloseAlpha(float elapsed)
    {
        return 1f - Mathf.Clamp01(elapsed / CloseDuration);
    }

    public static float GetCloseScale(float elapsed)
    {
        return Mathf.Lerp(1f, CloseScale, Mathf.Clamp01(elapsed / CloseDuration));
    }

    public static void Show(GameObject panel)
    {
        UiPanelTransition transition = panel.GetComponent<UiPanelTransition>();

        if (transition != null && transition.IsHiding)
        {
            panel.SetActive(false);
            panel.SetActive(true);
            return;
        }

        if (!panel.activeSelf)
            panel.SetActive(true);
    }

    public static void Hide(GameObject panel)
    {
        UiPanelTransition transition = panel.GetComponent<UiPanelTransition>();

        if (transition == null || !panel.activeInHierarchy)
        {
            panel.SetActive(false);
            return;
        }

        if (!transition.IsHiding)
            transition.StartCoroutine(transition.HideRoutine());
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float t = x - 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();

        IsHiding = false;

        group.alpha = 1f;
        group.blocksRaycasts = true;
        group.interactable = true;

        float scale = GetOpenScale(0f);
        Content.localScale = new Vector3(scale, scale, 1f);

        if (backdrop != null)
            backdrop.alpha = 0f;

        StartCoroutine(OpenRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        IsHiding = false;
        Content.localScale = Vector3.one;

        if (group != null)
            group.alpha = 1f;

        if (backdrop != null)
            backdrop.alpha = 1f;
    }

    private IEnumerator OpenRoutine()
    {
        float elapsed = 0f;
        float total = Mathf.Max(OpenDuration, BackdropDuration);

        while (elapsed < total)
        {
            elapsed += Time.unscaledDeltaTime;

            float scale = GetOpenScale(elapsed);
            Content.localScale = new Vector3(scale, scale, 1f);

            if (backdrop != null)
                backdrop.alpha = Mathf.Clamp01(elapsed / BackdropDuration);

            yield return null;
        }
    }

    private IEnumerator HideRoutine()
    {
        IsHiding = true;
        group.blocksRaycasts = false;
        group.interactable = false;

        float elapsed = 0f;

        while (elapsed < CloseDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            group.alpha = GetCloseAlpha(elapsed);
            float scale = GetCloseScale(elapsed);
            Content.localScale = new Vector3(scale, scale, 1f);

            yield return null;
        }

        gameObject.SetActive(false);
    }
}
