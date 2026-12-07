using System.Collections;
using UnityEngine;

public class ChapterManager : MonoBehaviour
{
    [Header("Chapters (theo thứ tự, chương cuối = nơi màn thắng hiện)")]
    [SerializeField] private ChapterData[] chapters;

    [Header("References")]
    [SerializeField] private MeteorSpawner meteorSpawner;
    [SerializeField] private BackgroundManager backgroundManager;
    [SerializeField] private ChapterCard chapterCard;

    public ChapterData CurrentChapter { get; private set; }

    public ChapterData FinalChapter => chapters != null && chapters.Length > 0 ? chapters[chapters.Length - 1] : null;

    public int ChapterCount => chapters != null ? chapters.Length : 0;
    public int FinalChapterIndex => ChapterCount - 1;

    public ChapterData GetChapter(int index)
    {
        return chapters != null && index >= 0 && index < chapters.Length ? chapters[index] : null;
    }

    public int IndexOfWave(int wave)
    {
        if (chapters == null || chapters.Length == 0)
            return -1;

        return GetChapterIndex(wave, System.Array.ConvertAll(chapters, c => c.Settings.lastWave));
    }
    public ChapterCard Card => chapterCard;

    public int WindDirection { get; private set; }

    private ChapterData shownChapter;

    private void Awake()
    {
        RemoveMissingChapters();
    }

    private Camera framedCamera;
    private float baseCameraSize;
    private float baseCameraY;
    private float spawnTopMargin;

    public float CameraSize => framedCamera != null ? framedCamera.orthographicSize : 0f;

    private bool EnsureCamera()
    {
        if (framedCamera != null)
            return true;

        framedCamera = Camera.main;
        if (framedCamera == null)
            return false;

        baseCameraSize = framedCamera.orthographicSize;
        baseCameraY = framedCamera.transform.position.y;
        spawnTopMargin = meteorSpawner != null ? baseCameraY + baseCameraSize - meteorSpawner.spawnY : 5f;
        return true;
    }

    private void ApplyCameraSize(float size)
    {
        if (size <= 0f || !EnsureCamera())
            return;

        framedCamera.orthographicSize = size;
        float y = CameraFraming.GetCameraY(size, baseCameraSize, baseCameraY);
        Vector3 position = framedCamera.transform.localPosition;
        position.y = y;

        CameraShake shake = framedCamera.GetComponent<CameraShake>();
        if (shake != null)
            shake.SetBasePosition(position);
        else
            framedCamera.transform.localPosition = position;

        if (meteorSpawner != null)
            meteorSpawner.spawnY = CameraFraming.GetSpawnY(y, size, spawnTopMargin);
    }

    private IEnumerator ZoomCamera(float to, float duration)
    {
        if (to <= 0f || !EnsureCamera())
            yield break;

        float from = framedCamera.orthographicSize;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            ApplyCameraSize(CameraFraming.LerpSize(from, to, duration <= 0f ? 1f : elapsed / duration));
            yield return null;
        }
        ApplyCameraSize(to);
    }

    public void Configure(ChapterData[] chapterList, MeteorSpawner spawner, BackgroundManager background, ChapterCard card = null)
    {
        chapters = chapterList;
        meteorSpawner = spawner;
        backgroundManager = background;
        chapterCard = card;
        RemoveMissingChapters();
    }

    private void RemoveMissingChapters()
    {
        if (chapters != null)
            chapters = System.Array.FindAll(chapters, chapter => chapter != null);
    }

    public bool IsChapterStart(int wave)
    {
        return chapters != null && IsChapterStart(wave, System.Array.ConvertAll(chapters, c => c.Settings.firstWave));
    }

    public bool IsVictoryWave(int wave)
    {
        return FinalChapter != null && IsVictoryWave(wave, FinalChapter.Settings.lastWave);
    }

    public void PrepareWave(int wave)
    {
        if (chapters == null || chapters.Length == 0)
            return;

        int index = GetChapterIndex(wave, System.Array.ConvertAll(chapters, c => c.Settings.lastWave));
        CurrentChapter = chapters[index];
        ChapterSettings settings = CurrentChapter.Settings;

        WindDirection = settings.windEnabled ? (Random.value < 0.5f ? -1 : 1) : 0;

        if (meteorSpawner != null)
        {
            float angle = GetWindAngle(wave, settings.firstWave, settings.lastWave, settings.windStartAngle, settings.windEndAngle);
            meteorSpawner.WindRatio = GetWindRatio(angle, WindDirection);
        }

        if (CurrentChapter != shownChapter)
            ApplyLook(CurrentChapter);
    }

    public IEnumerator PlayTransition(int wave)
    {
        if (chapters == null || chapters.Length == 0)
            yield break;

        int nextIndex = GetChapterIndex(wave, System.Array.ConvertAll(chapters, c => c.Settings.lastWave));
        ChapterData next = chapters[nextIndex];
        ChapterSettings settings = next.Settings;

        if (shownChapter == null && nextIndex > 0)
            ApplyLook(chapters[nextIndex - 1]);

        if (chapterCard == null)
        {
            ApplyLook(next);
            yield break;
        }

        StartCoroutine(chapterCard.Play(settings));

        float elapsed = 0f;
        while (elapsed < ChapterCard.FadeIn)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (backgroundManager != null)
            StartCoroutine(backgroundManager.FadeTo(settings.background, settings.backgroundTint, ChapterCard.Hold));

        StartCoroutine(ZoomCamera(settings.cameraSize, ChapterCard.Hold));

        if (meteorSpawner != null)
            meteorSpawner.SetLook(settings.meteorTint, settings.bossTint, settings.fireTrail);

        shownChapter = next;

        while (elapsed < ChapterCard.Duration || chapterCard.IsPlaying)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void ApplyLook(ChapterData chapter)
    {
        ChapterSettings settings = chapter.Settings;

        ApplyCameraSize(settings.cameraSize);

        if (backgroundManager != null)
            backgroundManager.ApplyLook(settings.background, settings.backgroundTint);

        if (meteorSpawner != null)
            meteorSpawner.SetLook(settings.meteorTint, settings.bossTint, settings.fireTrail);

        shownChapter = chapter;
    }

    public static int GetChapterIndex(int wave, int[] lastWaves)
    {
        for (int i = 0; i < lastWaves.Length; i++)
        {
            if (wave <= lastWaves[i])
                return i;
        }

        return lastWaves.Length - 1;
    }

    public static bool IsChapterStart(int wave, int[] firstWaves)
    {
        if (wave <= 1)
            return false;

        foreach (int firstWave in firstWaves)
        {
            if (wave == firstWave)
                return true;
        }

        return false;
    }

    public static bool IsVictoryWave(int wave, int finalLastWave)
    {
        return wave == finalLastWave;
    }

    public static float GetWindAngle(int wave, int firstWave, int lastWave, float startAngle, float endAngle)
    {
        if (wave >= lastWave)
            return endAngle;

        if (wave <= firstWave)
            return startAngle;

        float t = (float)(wave - firstWave) / (lastWave - firstWave);
        return Mathf.Lerp(startAngle, endAngle, t);
    }

    public static float GetWindRatio(float angleDegrees, int direction)
    {
        return direction * Mathf.Tan(angleDegrees * Mathf.Deg2Rad);
    }
}
