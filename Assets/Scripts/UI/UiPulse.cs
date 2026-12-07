using UnityEngine;
using UnityEngine.UI;

public class UiPulse : MonoBehaviour
{
    public enum Mode { Breathe, Blink }

    [SerializeField] private Mode mode = Mode.Breathe;
    [SerializeField] private float period = 1.6f;

    private Graphic graphic;
    private UiButtonFeedback feedback;
    private float baseAlpha = 1f;
    private float startTime;

    public float CurrentValue { get; private set; } = 1f;

    public static float GetValue(Mode mode, float time, float period)
    {
        float wave = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * time / period);

        return mode == Mode.Breathe
            ? 1f + 0.03f * (1f - wave)
            : 0.4f + 0.6f * wave;
    }

    private void Awake()
    {
        graphic = GetComponent<Graphic>();
        feedback = GetComponent<UiButtonFeedback>();

        if (graphic != null)
            baseAlpha = graphic.color.a;
    }

    private void OnEnable()
    {
        startTime = Time.unscaledTime;
    }

    private void OnDisable()
    {
        CurrentValue = 1f;

        if (mode == Mode.Breathe)
            transform.localScale = Vector3.one;
        else
            SetAlpha(baseAlpha);
    }

    private void Update()
    {
        float value = GetValue(mode, Time.unscaledTime - startTime, period);
        CurrentValue = value;

        if (mode == Mode.Breathe)
        {
            if (feedback == null)
                transform.localScale = new Vector3(value, value, 1f);
        }
        else
        {
            SetAlpha(baseAlpha * value);
        }
    }

    private void SetAlpha(float alpha)
    {
        if (graphic == null)
            return;

        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}
