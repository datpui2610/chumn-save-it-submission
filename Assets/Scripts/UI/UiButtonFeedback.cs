using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UiButtonFeedback : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public const float HoverScale = 1.04f;
    public const float PressedScale = 0.94f;
    public const float HoverBrightness = 1.15f;
    public const float PressedDim = 0.7f;
    public const float DisabledDim = 0.5f;

    private const float ScaleSharpness = 30f;

    [SerializeField] private bool playClick = true;
    [SerializeField] private bool applyTint = true;
    [SerializeField] private Graphic tintTarget;

    private Button button;
    private UiPulse pulse;
    private Color baseColor = Color.white;
    private bool hovered;
    private bool pressed;

    public bool PlaysClick => playClick;

    public static float GetTargetScale(bool hovered, bool pressed, bool interactable)
    {
        if (!interactable)
            return 1f;
        if (pressed)
            return PressedScale;
        return hovered ? HoverScale : 1f;
    }

    public static Color GetTint(Color baseColor, bool hovered, bool pressed, bool interactable)
    {
        float k = !interactable ? DisabledDim : pressed ? PressedDim : hovered ? HoverBrightness : 1f;
        return new Color(
            Mathf.Min(baseColor.r * k, 1f),
            Mathf.Min(baseColor.g * k, 1f),
            Mathf.Min(baseColor.b * k, 1f),
            baseColor.a);
    }

    public static Color GetPressedColor(Color highlightedColor)
    {
        return GetTint(highlightedColor, false, true, true);
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        pulse = GetComponent<UiPulse>();

        if (tintTarget == null)
            tintTarget = button.targetGraphic;

        if (tintTarget != null)
            baseColor = tintTarget.color;

        if (!applyTint && button.transition == Selectable.Transition.ColorTint)
        {
            ColorBlock colors = button.colors;
            colors.pressedColor = GetPressedColor(colors.highlightedColor);
            button.colors = colors;
        }
    }

    public void SetBaseColor(Color color)
    {
        baseColor = color;
        if (tintTarget != null)
            tintTarget.color = color;
    }

    private void OnDisable()
    {
        hovered = false;
        pressed = false;
        transform.localScale = Vector3.one;

        if (applyTint && tintTarget != null)
            tintTarget.color = baseColor;
    }

    private void Update()
    {
        bool interactable = button.IsInteractable();

        float target = GetTargetScale(hovered, pressed, interactable);
        if (pulse != null && interactable && !hovered && !pressed)
            target = pulse.CurrentValue;

        float current = transform.localScale.x;
        float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-ScaleSharpness * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(next, next, 1f);

        if (applyTint && tintTarget != null)
            tintTarget.color = GetTint(baseColor, hovered, pressed, interactable);
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData eventData) => pressed = true;

    public void OnPointerUp(PointerEventData eventData) => pressed = false;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!playClick || !button.IsInteractable() || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(AudioManager.Instance.clickSFX);
    }
}
