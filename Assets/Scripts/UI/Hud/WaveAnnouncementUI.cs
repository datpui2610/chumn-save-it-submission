using UnityEngine;
using TMPro;
using System.Collections;

public class WaveAnnouncementUI : MonoBehaviour
{
    [Header("References")]
    public WaveManager waveManager;
    public TMP_Text announcementText;

    [Header("Timing")]
    public float showDuration = 1.5f;

    [Header("Style (tool Style HUD gán, để trống được)")]
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private CanvasGroup band;
    [SerializeField] private Color subtitleColor = new Color32(0xFF, 0xD9, 0x66, 0xFF);
    [SerializeField] private Color bossSubtitleColor = new Color32(0xFF, 0x33, 0x66, 0xFF);
    [SerializeField] private UiPulse bossPulse;

    private const float GrowTime = 0.35f;
    private const float SettleTime = 0.15f;
    private const float ShrinkTime = 0.3f;
    private const float PeakScale = 1.3f;

    private Coroutine announcementCoroutine;

    public static float GetScale(float elapsed, float duration)
    {
        if (elapsed <= 0f)
            return 0f;

        if (elapsed < GrowTime)
        {
            float t = elapsed / GrowTime;
            return PeakScale * (1f - (1f - t) * (1f - t));
        }

        if (elapsed < GrowTime + SettleTime)
        {
            return Mathf.Lerp(PeakScale, 1f, (elapsed - GrowTime) / SettleTime);
        }

        float shrinkStart = Mathf.Max(duration - ShrinkTime, GrowTime + SettleTime);

        if (elapsed < shrinkStart)
            return 1f;

        float k = (elapsed - shrinkStart) / ShrinkTime;

        if (k >= 1f)
            return 0f;

        return 1f - k * k;
    }

    public static string GetTitle(int wave)
    {
        return Loc.Format("wave.title", wave);
    }

    public static string GetSubtitle(bool isBossWave)
    {
        return GetSubtitle(isBossWave, 0);
    }

    public static string GetSubtitle(bool isBossWave, int windDirection)
    {
        if (windDirection == 0)
            return Loc.Get(isBossWave ? "wave.boss" : "wave.ready");

        string wind = Loc.Get(windDirection > 0 ? "wave.wind_right" : "wave.wind_left");
        return isBossWave ? Loc.Format("wave.boss_with", wind) : wind;
    }

    private void OnEnable()
    {
        Loc.Changed += ApplyTexts;

        if (waveManager != null)
        {
            waveManager.OnWaveStarted +=
                ShowWaveAnnouncement;
        }
    }

    private void OnDisable()
    {
        Loc.Changed -= ApplyTexts;

        if (waveManager != null)
        {
            waveManager.OnWaveStarted -=
                ShowWaveAnnouncement;
        }
    }

    private void Start()
    {
        if (waveManager == null)
        {
            Debug.LogError(
                "❌ WaveAnnouncementUI chưa được gán WaveManager!"
            );

            return;
        }

        if (announcementText == null)
        {
            Debug.LogError(
                "❌ WaveAnnouncementUI chưa được gán Announcement Text!"
            );

            return;
        }
    }

    private void Awake()
    {
        if (announcementText != null)
        {
            announcementText.enabled = false;
        }

        SetExtrasVisible(false, 0f);
    }

    private void SetExtrasVisible(bool visible, float scale)
    {
        if (subtitleText != null)
        {
            subtitleText.enabled = visible;
        }

        if (!visible && bossPulse != null)
        {
            bossPulse.enabled = false;
        }

        if (band != null)
        {
            band.alpha = visible ? Mathf.Clamp01(scale) : 0f;
        }
    }

    private void ShowWaveAnnouncement(
        int wave
    )
    {
        if (announcementCoroutine != null)
        {
            StopCoroutine(
                announcementCoroutine
            );
        }

        announcementCoroutine =
            StartCoroutine(
                AnnouncementRoutine(wave)
            );
    }

    private IEnumerator AnnouncementRoutine(
        int wave
    )
    {
        bool isBoss =
            waveManager.IsBossWave;

        shownWave = wave;
        shownBoss = isBoss;
        shownWind = waveManager.CurrentWindDirection;
        ApplyTexts();

        if (subtitleText != null)
        {
            subtitleText.color = isBoss ? bossSubtitleColor : subtitleColor;

            if (bossPulse != null)
            {
                bossPulse.enabled = isBoss;
            }
        }

        RectTransform rect =
            announcementText.rectTransform;

        rect.localScale = Vector3.zero;

        announcementText.enabled = true;
        SetExtrasVisible(true, 0f);

        for (float t = 0f; t < showDuration; t += Time.deltaTime)
        {
            float scale =
                GetScale(t, showDuration);

            rect.localScale =
                Vector3.one *
                scale;

            SetExtrasVisible(true, scale);

            yield return null;
        }

        announcementText.enabled = false;
        SetExtrasVisible(false, 0f);

        rect.localScale = Vector3.one;

        announcementCoroutine = null;
    }

    private int shownWave = -1;
    private bool shownBoss;
    private int shownWind;

    private void ApplyTexts()
    {
        if (shownWave < 0 || announcementText == null)
            return;

        if (subtitleText != null)
        {
            announcementText.text = GetTitle(shownWave);
            subtitleText.text = GetSubtitle(shownBoss, shownWind);
        }
        else
        {
            announcementText.text = shownBoss ? GetTitle(shownWave) + " - BOSS!" : GetTitle(shownWave);
        }
    }
}
