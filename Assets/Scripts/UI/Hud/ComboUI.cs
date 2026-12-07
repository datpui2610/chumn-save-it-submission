using System.Globalization;
using TMPro;
using UnityEngine;

public class ComboUI : MonoBehaviour
{
    public const float PunchTime = 0.15f;
    public const float PunchStart = 1.25f;
    public const float FadeTime = 0.3f;
    private const int MinCountToShow = 2;

    private static readonly Color DoubleColor = new Color(1f, 0.6f, 0.2f, 1f);
    private static readonly Color TripleColor = new Color(1f, 0.35f, 0.2f, 1f);

    [SerializeField] private TMP_Text label;

    private int shownCount;
    private float punchTimer = PunchTime;

    public static string Format(int count, float multiplier)
    {
        return Loc.Format("hud.combo", count, multiplier.ToString("0.#", CultureInfo.InvariantCulture));
    }

    public static Color GetColor(float multiplier)
    {
        if (multiplier >= 3f) return TripleColor;
        if (multiplier >= 2f) return DoubleColor;
        if (multiplier >= 1.5f) return UiPalette.Gold;
        return UiPalette.Text;
    }

    public static float GetPunchScale(float t)
    {
        return Mathf.Lerp(PunchStart, 1f, Mathf.Clamp01(t / PunchTime));
    }

    private void Awake()
    {
        if (label == null)
            label = GetComponent<TMP_Text>();

        if (label != null)
            label.alpha = 0f;
    }

    private void Update()
    {
        if (label == null)
            return;

        ComboTracker tracker = ComboTracker.Instance;
        int count = tracker != null ? tracker.Count : 0;

        if (count >= MinCountToShow)
        {
            if (count > shownCount)
                punchTimer = 0f;

            label.text = Format(count, tracker.Multiplier);
            label.color = GetColor(tracker.Multiplier);
            label.alpha = 1f;
            shownCount = count;
        }
        else
        {
            shownCount = 0;
            label.alpha = Mathf.Max(0f, label.alpha - Time.deltaTime / FadeTime);
        }

        punchTimer += Time.deltaTime;
        label.rectTransform.localScale = Vector3.one * GetPunchScale(punchTimer);
    }
}
