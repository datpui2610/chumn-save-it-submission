using TMPro;
using UnityEngine;

public class GameOverSequence : MonoBehaviour
{
    public const float BackdropDuration = 0.3f;
    public const float BackdropAlpha = 0.75f;
    public const float TitleDelay = 0.2f;
    public const float TitleDuration = 0.35f;
    public const float TitleDropHeight = 300f;
    public const float StatsDelay = 0.5f;
    public const float StatsFade = 0.15f;
    public const float CountDuration = 0.6f;
    public const float ButtonsDelay = 1f;
    public const float ButtonsFade = 0.15f;
    public const float BadgeDelay = StatsDelay + CountDuration;
    public const float BadgeDuration = 0.3f;
    public const float BadgePop = 0.25f;
    public const float SparklePeriod = 0.9f;
    public const int SparkleCount = 4;

    [SerializeField] private CanvasGroup backdrop;
    [SerializeField] private RectTransform title;
    [SerializeField] private CanvasGroup statsCard;
    [SerializeField] private TMP_Text waveNumber;
    [SerializeField] private TMP_Text bestText;
    [SerializeField] private RectTransform recordBadge;
    [SerializeField] private RectTransform[] sparkles;
    [SerializeField] private CanvasGroup buttons;

    private Vector2 titleHome;
    private float elapsed;
    private int wave;
    private bool isRecord;

    public static int GetCountUpValue(int target, float elapsed)
    {
        if (elapsed <= 0f)
            return 0;

        return Mathf.RoundToInt(target * Mathf.Clamp01(elapsed / CountDuration));
    }

    public static bool AreButtonsReady(float elapsed)
    {
        return elapsed >= ButtonsDelay;
    }

    public static float GetBadgeScale(float elapsed)
    {
        if (elapsed <= 0f || elapsed >= BadgeDuration)
            return 1f;

        return 1f + BadgePop * Mathf.Sin(Mathf.PI * elapsed / BadgeDuration);
    }

    public static float GetTitleOffset(float elapsed)
    {
        return TitleDropHeight * (1f - EaseOutBounce(Mathf.Clamp01(elapsed / TitleDuration)));
    }

    public static float GetSparkleScale(float elapsed, int index)
    {
        float phase = elapsed / SparklePeriod + index / (float)SparkleCount;
        return Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * phase));
    }

    public static string FormatBest(int bestWave)
    {
        return Loc.Format("stats.best", bestWave);
    }

    private static float EaseOutBounce(float x)
    {
        const float n = 7.5625f;
        const float d = 2.75f;

        if (x < 1f / d)
            return n * x * x;

        if (x < 2f / d)
        {
            x -= 1.5f / d;
            return n * x * x + 0.75f;
        }

        if (x < 2.5f / d)
        {
            x -= 2.25f / d;
            return n * x * x + 0.9375f;
        }

        x -= 2.625f / d;
        return n * x * x + 0.984375f;
    }

    private void Awake()
    {
        titleHome = title.anchoredPosition;
    }

    private void OnEnable()
    {
        WaveManager waveManager = FindAnyObjectByType<WaveManager>();
        wave = waveManager != null ? waveManager.CurrentWave : 0;
        isRecord = HighScore.IsNewRecord(wave);
        bestText.text = FormatBest(HighScore.BestWave);

        elapsed = 0f;
        Apply();
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        backdrop.alpha = BackdropAlpha * Mathf.Clamp01(elapsed / BackdropDuration);

        title.gameObject.SetActive(elapsed >= TitleDelay);
        title.anchoredPosition = titleHome + Vector2.up * GetTitleOffset(elapsed - TitleDelay);

        statsCard.alpha = Mathf.Clamp01((elapsed - StatsDelay) / StatsFade);
        waveNumber.text = GetCountUpValue(wave, elapsed - StatsDelay).ToString();

        bool ready = AreButtonsReady(elapsed);
        buttons.interactable = ready;
        buttons.blocksRaycasts = ready;
        buttons.alpha = Mathf.Clamp01((elapsed - ButtonsDelay) / ButtonsFade);

        bool showBadge = isRecord && elapsed >= BadgeDelay;
        recordBadge.gameObject.SetActive(showBadge);

        if (!showBadge)
            return;

        float badgeTime = elapsed - BadgeDelay;
        float scale = GetBadgeScale(badgeTime);
        recordBadge.localScale = new Vector3(scale, scale, 1f);

        for (int i = 0; i < sparkles.Length; i++)
        {
            float sparkle = GetSparkleScale(badgeTime, i);
            sparkles[i].localScale = new Vector3(sparkle, sparkle, 1f);
        }
    }
}
