using System.Collections;
using UnityEngine;

public class VolcanoEruptions : MonoBehaviour
{
    public const float StoneSpeedMultiplier = 1.3f;
    public const float StoneSpread = 3f;
    public const float WarningTime = 1.2f;
    public const float BossWarningTime = 0.4f;
    public const float WarningScale = 2f;
    public const float StoneInterval = 0.15f;
    public const int BossEruptions = 2;

    public static readonly Color WarningColor = new Color(1f, 0.45f, 0.15f, 1f);

    [SerializeField] private MeteorSpawner meteorSpawner;

    private ChapterSettings chapter;
    private int wave;
    private bool trackBoss;
    private MeteorHealth boss;

    public int EruptionsStarted { get; private set; }
    public int BossEruptionsDone { get; private set; }

    public void Configure(MeteorSpawner spawner)
    {
        meteorSpawner = spawner;
    }

    private void Awake()
    {
        if (meteorSpawner == null)
            meteorSpawner = FindAnyObjectByType<MeteorSpawner>();
    }

    private void OnDisable()
    {
        StopWave();
    }

    public void BeginWave(int waveNumber, ChapterSettings chapterSettings, float spawnDuration, bool isBossWave)
    {
        StopWave();

        if (chapterSettings == null || !chapterSettings.volcanoEnabled || meteorSpawner == null)
            return;

        chapter = chapterSettings;
        wave = waveNumber;
        EruptionsStarted = 0;
        BossEruptionsDone = 0;
        trackBoss = isBossWave;

        if (trackBoss)
            meteorSpawner.OnBossSpawned += HandleBossSpawned;

        int count = GetEruptionCount(wave, chapter.firstWave, chapter.lastWave, chapter.eruptionsAtStart, chapter.eruptionsAtEnd);
        StartCoroutine(RunEruptions(count, spawnDuration));
    }

    public void StopWave()
    {
        StopAllCoroutines();

        if (meteorSpawner != null)
            meteorSpawner.OnBossSpawned -= HandleBossSpawned;

        if (boss != null)
            boss.OnMeteorDestroyed -= HandleBossDestroyed;

        boss = null;
        trackBoss = false;
    }

    private IEnumerator RunEruptions(int count, float spawnDuration)
    {
        float elapsed = 0f;

        for (int k = 1; k <= count; k++)
        {
            float at = GetEruptionTime(k, count, spawnDuration);
            while (elapsed < at)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            EruptionsStarted++;
            float center = Random.Range(meteorSpawner.minX, meteorSpawner.maxX);
            StartCoroutine(SpawnStones(center, WarningTime));
        }
    }

    private IEnumerator SpawnStones(float centerX, float warningTime)
    {
        int stones = chapter.stonesPerEruption;

        for (int i = 0; i < stones; i++)
        {
            float landingX = GetStoneLandingX(centerX, i, stones, StoneSpread, meteorSpawner.minX, meteorSpawner.maxX);

            meteorSpawner.SpawnExtra(
                meteorSpawner.smallMeteorPrefab,
                wave,
                landingX,
                StoneSpeedMultiplier,
                warningTime,
                WarningScale,
                WarningColor
            );

            yield return new WaitForSeconds(StoneInterval);
        }
    }

    private void HandleBossSpawned(MeteorHealth spawned)
    {
        if (!trackBoss || spawned == null)
            return;

        boss = spawned;
        boss.OnMeteorDestroyed += HandleBossDestroyed;
    }

    private void Update()
    {
        if (boss == null)
            return;

        int due = GetBossEruptionsDue(boss.CurrentHealth, boss.maxHealth, BossEruptionsDone);
        for (int i = 0; i < due; i++)
            BossErupt(boss.transform.position.x);
    }

    private void HandleBossDestroyed(MeteorHealth destroyed)
    {
        destroyed.OnMeteorDestroyed -= HandleBossDestroyed;

        int due = GetBossEruptionsDue(0, destroyed.maxHealth, BossEruptionsDone);
        float x = destroyed.transform.position.x;
        for (int i = 0; i < due; i++)
            BossErupt(x);

        boss = null;
    }

    private void BossErupt(float bossX)
    {
        if (BossEruptionsDone >= BossEruptions)
            return;

        BossEruptionsDone++;
        float center = Mathf.Clamp(bossX, meteorSpawner.minX, meteorSpawner.maxX);
        StartCoroutine(SpawnStones(center, BossWarningTime));
    }

    public static int GetEruptionCount(int wave, int firstWave, int lastWave, int atStart, int atEnd)
    {
        return Mathf.RoundToInt(ChapterManager.GetWindAngle(wave, firstWave, lastWave, atStart, atEnd));
    }

    public static float GetEruptionTime(int k, int n, float spawnDuration)
    {
        if (n <= 0)
            return 0f;

        return k / (n + 1f) * spawnDuration;
    }

    public static float GetStoneLandingX(float centerX, int index, int count, float spread, float minX, float maxX)
    {
        float x = count <= 1
            ? centerX
            : Mathf.Lerp(centerX - spread, centerX + spread, (float)index / (count - 1));

        return Mathf.Clamp(x, minX, maxX);
    }

    public static int GetBossEruptionsDue(int currentHealth, int maxHealth, int alreadyDone)
    {
        int reached;
        if (currentHealth <= 0)
        {
            reached = BossEruptions;
        }
        else
        {
            reached = 0;
            if (currentHealth * 3 <= maxHealth * 2) reached++;
            if (currentHealth * 3 <= maxHealth) reached++;
        }

        return Mathf.Max(0, reached - alreadyDone);
    }

    public static int GetExtraStones(ChapterSettings chapter, int wave, bool isBossWave)
    {
        if (chapter == null || !chapter.volcanoEnabled)
            return 0;

        int eruptions = GetEruptionCount(wave, chapter.firstWave, chapter.lastWave, chapter.eruptionsAtStart, chapter.eruptionsAtEnd);
        int bossStones = isBossWave ? BossEruptions * chapter.stonesPerEruption : 0;
        return eruptions * chapter.stonesPerEruption + bossStones;
    }
}
