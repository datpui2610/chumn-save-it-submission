using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChapterProgressUI : MonoBehaviour
{
    public enum MarkerState
    {
        Far,
        Near,
        Passed
    }

    public const float FillSharpness = 10f;
    public const float PulsePeriod = 0.8f;
    public const float FarScale = 0.75f;
    public const float NearScale = 1.1f;
    public const float PulseAmount = 0.2f;
    public const float UnderWarningAlpha = 0.25f;

    [SerializeField] private WaveManager waveManager;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text chapterLabel;
    [SerializeField] private TMP_Text countLabel;
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform[] bossMarkers;

    private float shown = -1f;
    private string shownKey;
    private int[] markerWaves;
    private ShopManager shop;

    public float DisplayedProgress => Mathf.Max(0f, shown);

    public static float GetProgress(int wave, int firstWave, int lastWave, int totalMeteors, int remainingMeteors)
    {
        int waveCount = Mathf.Max(1, lastWave - firstWave + 1);
        if (wave > lastWave)
            return 1f;

        float waveDone = totalMeteors > 0
            ? Mathf.Clamp01((totalMeteors - remainingMeteors) / (float)totalMeteors)
            : 0f;

        return Mathf.Clamp01((wave - firstWave + waveDone) / waveCount);
    }

    public static int GetWaveInChapter(int wave, int firstWave)
    {
        return wave - firstWave + 1;
    }

    public static float GetMarkerPosition(int bossWave, int firstWave, int lastWave)
    {
        int waveCount = Mathf.Max(1, lastWave - firstWave + 1);
        return (bossWave - firstWave + 0.5f) / waveCount;
    }

    public static bool IsEndless(int wave, int finalLastWave)
    {
        return wave > finalLastWave;
    }

    public static MarkerState GetMarkerState(int wave, int bossWave)
    {
        if (wave > bossWave)
            return MarkerState.Passed;

        return bossWave - wave <= 1 ? MarkerState.Near : MarkerState.Far;
    }

    public static float GetMarkerScale(MarkerState state, float time)
    {
        if (state != MarkerState.Near)
            return FarScale;

        return NearScale + PulseAmount * Mathf.Sin(time / PulsePeriod * Mathf.PI * 2f);
    }

    public static float GetMarkerAlpha(MarkerState state)
    {
        switch (state)
        {
            case MarkerState.Near: return 1f;
            case MarkerState.Far: return 0.6f;
            default: return 0.45f;
        }
    }

    private void Awake()
    {
        if (waveManager == null)
            waveManager = FindAnyObjectByType<WaveManager>();

        shop = FindAnyObjectByType<ShopManager>();
    }

    public static float GetPlateAlpha(float hudAlpha, bool warningUnder)
    {
        return warningUnder ? Mathf.Min(hudAlpha, UnderWarningAlpha) : hudAlpha;
    }

    public bool IsWarningUnderBar()
    {
        if (WarningMarker.Active.Count == 0)
            return false;

        Camera cam = Camera.main;
        if (cam == null)
            return false;

        Vector3[] corners = new Vector3[4];
        ((RectTransform)transform).GetWorldCorners(corners);
        Rect bar = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);

        foreach (WarningMarker marker in WarningMarker.Active)
        {
            if (marker != null && bar.Overlaps(marker.GetScreenRect(cam)))
                return true;
        }

        return false;
    }

    private void OnEnable() { Loc.Changed += HandleLanguageChanged; }
    private void OnDisable() { Loc.Changed -= HandleLanguageChanged; }
    private void HandleLanguageChanged() { shownKey = null; }

    private void Update()
    {
        ChapterManager chapters = waveManager != null ? waveManager.AttachedChapters : null;
        ChapterData chapter = chapters != null ? chapters.GetChapter(chapters.IndexOfWave(waveManager.CurrentWave)) : null;
        bool visible = chapter != null && waveManager.TotalMeteorCount > 0;
        bool cardPlaying = chapters != null && chapters.Card != null && chapters.Card.IsPlaying;
        if (group != null)
            group.alpha = visible ? GetPlateAlpha(WaveUI.GetHudAlpha(cardPlaying, shop != null && shop.IsShopOpen), IsWarningUnderBar()) : 0f;
        if (!visible)
            return;

        ChapterSettings settings = chapter.Settings;
        int wave = waveManager.CurrentWave;
        bool endless = chapters.FinalChapter != null && IsEndless(wave, chapters.FinalChapter.Settings.lastWave);

        float target = endless ? 1f : GetProgress(wave, settings.firstWave, settings.lastWave, waveManager.TotalMeteorCount, waveManager.CurrentMeteorCount);
        shown = shown < 0f || target < shown ? target : Mathf.Lerp(shown, target, 1f - Mathf.Exp(-FillSharpness * Time.deltaTime));
        if (fill != null)
            fill.anchorMax = new Vector2(shown, 1f);

        string key = settings.chapterNumber + ":" + wave + ":" + endless;
        if (key != shownKey)
        {
            shownKey = key;
            if (chapterLabel != null)
                chapterLabel.text = Loc.Format("chapter.number", settings.chapterNumber);
            if (countLabel != null)
                countLabel.text = endless
                    ? Loc.Get("hud.endless")
                    : GetWaveInChapter(wave, settings.firstWave) + "/" + (settings.lastWave - settings.firstWave + 1);

            PlaceMarkers(settings, endless);
        }

        AnimateMarkers(wave);
    }

    private void PlaceMarkers(ChapterSettings settings, bool endless)
    {
        if (bossMarkers == null)
            return;

        if (markerWaves == null || markerWaves.Length != bossMarkers.Length)
            markerWaves = new int[bossMarkers.Length];

        int interval = waveManager.BossWaveInterval;
        int index = 0;
        if (!endless && interval > 0)
        {
            for (int w = settings.firstWave; w <= settings.lastWave && index < bossMarkers.Length; w++)
            {
                if (!WaveManager.IsBossWaveNumber(w, interval))
                    continue;

                markerWaves[index] = w;
                RectTransform marker = bossMarkers[index++];
                if (marker == null)
                    continue;

                float x = GetMarkerPosition(w, settings.firstWave, settings.lastWave);
                marker.anchorMin = new Vector2(x, marker.anchorMin.y);
                marker.anchorMax = new Vector2(x, marker.anchorMax.y);
                marker.gameObject.SetActive(true);
            }
        }

        for (; index < bossMarkers.Length; index++)
        {
            markerWaves[index] = 0;
            if (bossMarkers[index] != null)
                bossMarkers[index].gameObject.SetActive(false);
        }
    }

    private void AnimateMarkers(int wave)
    {
        if (bossMarkers == null || markerWaves == null)
            return;

        for (int i = 0; i < bossMarkers.Length; i++)
        {
            RectTransform marker = bossMarkers[i];
            if (marker == null || !marker.gameObject.activeSelf)
                continue;

            MarkerState state = GetMarkerState(wave, markerWaves[i]);
            marker.localScale = Vector3.one * GetMarkerScale(state, Time.time);

            Graphic graphic = marker.GetComponent<Graphic>();
            if (graphic != null)
            {
                Color color = state == MarkerState.Passed ? Color.gray : Color.white;
                color.a = GetMarkerAlpha(state);
                graphic.color = color;
            }
        }
    }
}
