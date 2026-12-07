using UnityEngine;
using System.Collections;
using System;

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    public MeteorSpawner meteorSpawner;
    public GameManager gameManager;
    public ShopManager shopManager;

    [Header("Wave Settings")]
    public int startingMeteorCount = 5;
    public int extraMeteorPerWave = 2;

    [Header("Spawn Speed")]
    public float startingSpawnInterval = 1.5f;
    public float intervalDecreasePerWave = 0.1f;
    public float minimumSpawnInterval = 0.7f;

    [Header("Wave Delay")]
    public float delayBetweenWaves = 3f;
    [SerializeField] private float waveStartDelay = 1.5f;

    public float WaveStartDelay => waveStartDelay;

    [Header("Boss Wave")]
    [SerializeField] private int bossWaveInterval = 5;

    public int CurrentWave { get; private set; }

    public int BossWaveInterval => bossWaveInterval;

    [Header("Chapters")]
    [SerializeField] private int firstWave = 1;
    [SerializeField] private ChapterManager chapterManager;
    [SerializeField] private VictoryScreen victoryScreen;
    [SerializeField] private ChapterCompleteScreen completeScreen;
    [SerializeField] private VolcanoEruptions volcano;

    private bool victoryShown;
    private bool runStart;
    private bool skipTransition;
    private int carriedCoins;
    private bool forceStartShop;

    public int FirstWave => firstWave;

    public bool CountsForRecord => !IsTestRun && (ChapterRun.IsSelected || firstWave == 1);

    public bool IsTestRun { get; private set; }

    public void MarkTestRun()
    {
        IsTestRun = true;
    }

    [Header("Thử nhanh (chỉ khi Play trong Editor)")]
    [Tooltip("0 = tắt. Đang Play: kéo số nào thì nhảy tới đợt đó (lượt thử: không ghi BEST / STAR).")]
    [Range(0, 30)]
    [SerializeField] private int debugGoToWave = 0;

    public const int DebugMaxWave = 30;

#if UNITY_EDITOR
    private int debugAppliedWave;
    private bool debugJumpPending;

    private void OnValidate()
    {
        if (Application.isPlaying && debugGoToWave > 0 && debugGoToWave != debugAppliedWave)
            debugJumpPending = true;
    }

    private void Update()
    {
        if (!debugJumpPending)
            return;

        debugJumpPending = false;
        DebugGoToWave(debugGoToWave);
    }

    [ContextMenu("+1000 Coin")]
    private void DebugAddCoins()
    {
        if (Application.isPlaying && CoinManager.Instance != null)
            CoinManager.Instance.AddCoins(1000);
    }

    [ContextMenu("Hồi đầy máu tàu")]
    private void DebugFullHeal()
    {
        PlanetHealth planet = Application.isPlaying ? FindAnyObjectByType<PlanetHealth>() : null;
        if (planet != null)
            planet.Heal(planet.MaxHealth);
    }
#endif

    public void DebugGoToWave(int wave)
    {
        if (wave < 1)
            return;

        int target = Mathf.Min(wave, DebugMaxWave);
#if UNITY_EDITOR
        debugAppliedWave = target;
#endif
        MarkTestRun();
        StopWaves();

        foreach (MeteorHealth meteor in FindObjectsByType<MeteorHealth>())
            Destroy(meteor.gameObject);

        if (shopManager != null && shopManager.IsShopOpen)
            shopManager.CloseShop();

        PauseManager pause = FindAnyObjectByType<PauseManager>();
        if (pause != null && pause.IsPaused)
            pause.Resume();

        Time.timeScale = 1f;
        StartWaves(target);
    }

    public ChapterManager AttachedChapters => chapterManager;
    public VictoryScreen AttachedVictory => victoryScreen;
    public ChapterCompleteScreen AttachedComplete => completeScreen;
    public VolcanoEruptions AttachedVolcano => volcano;

    public void AttachVolcano(VolcanoEruptions eruptions)
    {
        volcano = eruptions;
    }

    public int CurrentWindDirection => chapterManager != null ? chapterManager.WindDirection : 0;

    public bool IsBossWave =>
        IsBossWaveNumber(CurrentWave, bossWaveInterval) &&
        meteorSpawner != null &&
        meteorSpawner.CanSpawnBoss;

    public int TotalMeteorCount { get; private set; }

    public int CurrentMeteorCount
    {
        get
        {
            if (meteorSpawner == null)
                return 0;

            return meteorSpawner.CurrentMeteorCount;
        }
    }

    public Action<int> OnWaveStarted;

    public Action OnWaveEnded;

    public Action<int> OnWaveCleared;

    private bool isRunning = true;

    private Coroutine waveCoroutine;

    private void Start()
    {
        CurrentWave = firstWave;

        isRunning = true;

        if (meteorSpawner == null)
        {
            Debug.LogError(
                "❌ WaveManager chưa được gán MeteorSpawner!"
            );

            return;
        }

        if (bossWaveInterval > 0 &&
            !meteorSpawner.CanSpawnBoss)
        {
            Debug.LogWarning(
                "⚠️ Chưa gán Boss Meteor Prefab → Boss Wave bị bỏ qua. " +
                "Chạy Tools > Chumn Boss > Setup Boss."
            );
        }

        if (shopManager == null)
        {
            shopManager =
                FindAnyObjectByType<ShopManager>();
        }

        BeginRun();
    }

    public void BeginRun()
    {
        forceStartShop = false;

        if (ChapterRun.IsEndless && chapterManager != null && chapterManager.FinalChapter != null)
        {
            BeginEndlessRun();
            return;
        }

        ChapterData chosen = ChapterRun.IsSelected && chapterManager != null
            ? chapterManager.GetChapter(ChapterRun.Selected)
            : null;

        carriedCoins = ChapterRun.IsSelected ? RunCarryOver.RestoreFor(ChapterRun.Selected) : 0;

        if (ChapterRun.IsSelected && CoinManager.Instance != null)
        {
            int bonus = RunCarryOver.TakeBonusCoins();
            CoinManager.Instance.AddCoins(bonus);
            carriedCoins += bonus;
        }

        StartWaves(
            chosen != null
                ? chosen.Settings.firstWave
                : firstWave
        );
    }

    private int FinalLastWave => chapterManager != null && chapterManager.FinalChapter != null
        ? chapterManager.FinalChapter.Settings.lastWave
        : int.MaxValue;

    private void BeginEndlessRun()
    {
        int finalLast = FinalLastWave;

        carriedCoins = EndlessSave.TryGetResume(finalLast, out int wave, out RunCarryOver.Snapshot snapshot)
            ? RunCarryOver.Apply(snapshot)
            : RunCarryOver.RestoreFor(chapterManager.FinalChapterIndex);

        if (CoinManager.Instance != null)
        {
            int bonus = RunCarryOver.TakeBonusCoins();
            CoinManager.Instance.AddCoins(bonus);
            carriedCoins += bonus;
        }

        forceStartShop = carriedCoins > 0;
        StartWaves(wave);
    }

    private void SaveEndlessCheckpoint()
    {
        if (chapterManager == null || !EndlessSave.ShouldSave(CurrentWave, FinalLastWave, CountsForRecord))
            return;

        EndlessSave.SaveCheckpoint(CurrentWave, RunCarryOver.Capture(chapterManager.FinalChapterIndex));
    }

    public void ForgetEndlessCheckpoint()
    {
        if (CurrentWave > FinalLastWave && CountsForRecord)
            EndlessSave.ClearCheckpoint();
    }

    public void AttachChapters(ChapterManager chapters, VictoryScreen victory = null, ChapterCompleteScreen complete = null)
    {
        chapterManager = chapters;
        victoryScreen = victory;
        completeScreen = complete;
    }

    public void StartWaves(int fromWave)
    {
        BeginWaveRoutine(fromWave, true);
    }

    public void ResumeCurrentWave()
    {
        BeginWaveRoutine(CurrentWave, false);
    }

    private void BeginWaveRoutine(int fromWave, bool freshRun)
    {
        if (meteorSpawner == null)
            return;

        if (waveCoroutine != null)
        {
            StopCoroutine(
                waveCoroutine
            );
        }

        CurrentWave =
            Mathf.Max(
                fromWave,
                1
            );

        isRunning = true;
        runStart = freshRun;
        skipTransition = !freshRun;

        waveCoroutine =
            StartCoroutine(
                WaveRoutine()
            );
    }

    private IEnumerator WaveRoutine()
    {
        while (isRunning)
        {
            int meteorCount =
                CalculateMeteorCount();

            float spawnInterval =
                CalculateSpawnInterval();

            bool isBossWave =
                IsBossWave;

            ChapterSettings waveChapter =
                ChapterOfWave(CurrentWave);

            int extraStones =
                volcano != null
                    ? VolcanoEruptions.GetExtraStones(waveChapter, CurrentWave, isBossWave)
                    : 0;

            int totalMeteorCount =
                meteorCount +
                (isBossWave ? 1 : 0) +
                extraStones;

            TotalMeteorCount =
                totalMeteorCount;

            bool resumed = skipTransition;
            skipTransition = false;

            if (!resumed &&
                chapterManager != null &&
                chapterManager.IsChapterStart(CurrentWave))
            {
                yield return chapterManager.PlayTransition(
                    CurrentWave
                );

                if (!isRunning)
                {
                    yield break;
                }
            }

            if (runStart)
            {
                runStart = false;

                ChapterData startChapter =
                    chapterManager != null
                        ? chapterManager.GetChapter(chapterManager.IndexOfWave(CurrentWave))
                        : null;

                int startCoins = startChapter != null ? startChapter.Settings.startCoins : 0;

                if (startChapter != null &&
                    (startCoins > 0 || carriedCoins > 0) &&
                    (CurrentWave == startChapter.Settings.firstWave || forceStartShop) &&
                    CoinManager.Instance != null &&
                    shopManager != null)
                {
                    if (startCoins > 0 && !forceStartShop)
                        CoinManager.Instance.AddCoins(startCoins);
                    carriedCoins = 0;
                    forceStartShop = false;

                    yield return null;
                    shopManager.OpenShop();

                    yield return new WaitUntil(
                        () =>
                            !shopManager.IsShopOpen
                    );

                    if (!isRunning)
                    {
                        yield break;
                    }
                }
            }

            if (chapterManager != null)
            {
                chapterManager.PrepareWave(
                    CurrentWave
                );
            }

            meteorSpawner.SetMeteorCount(
                totalMeteorCount
            );

            SaveEndlessCheckpoint();

            OnWaveStarted?.Invoke(
                CurrentWave
            );

            yield return new WaitForSeconds(
                waveStartDelay
            );

            if (!isRunning)
            {
                yield break;
            }

            if (volcano != null &&
                extraStones > 0)
            {
                volcano.BeginWave(
                    CurrentWave,
                    waveChapter,
                    meteorCount * spawnInterval,
                    isBossWave
                );
            }

            yield return StartCoroutine(
                meteorSpawner.SpawnWave(
                    meteorCount,
                    spawnInterval,
                    CurrentWave,
                    isBossWave
                )
            );

            if (!isRunning)
            {
                yield break;
            }

            yield return StartCoroutine(
                WaitForAllMeteorsCleared()
            );

            if (!isRunning)
            {
                yield break;
            }

            yield return new WaitForSeconds(
                delayBetweenWaves
            );

            if (!isRunning)
            {
                yield break;
            }

            OnWaveEnded?.Invoke();

            int chapterIndex =
                chapterManager != null
                    ? chapterManager.IndexOfWave(CurrentWave)
                    : -1;

            ChapterData doneChapter =
                chapterManager != null
                    ? chapterManager.GetChapter(chapterIndex)
                    : null;

            if (completeScreen != null &&
                doneChapter != null &&
                chapterIndex < chapterManager.FinalChapterIndex &&
                CurrentWave == doneChapter.Settings.lastWave)
            {
                OnWaveCleared?.Invoke(CurrentWave);

                yield return new WaitUntil(
                    () =>
                        !FreeSpinScreen.IsAnyShowing
                );

                if (!isRunning)
                {
                    yield break;
                }

                int stars =
                    GrantChapterReward(
                        chapterIndex,
                        doneChapter.Settings
                    );

                completeScreen.Show(
                    Loc.Format("complete.title", doneChapter.Settings.chapterNumber),
                    ChapterCompleteScreen.FormatReward(stars),
                    chapterIndex
                );

                StopWaves();
                yield break;
            }

            if (chapterManager != null &&
                victoryScreen != null &&
                chapterManager.FinalChapter != null &&
                VictoryScreen.ShouldShow(
                    CurrentWave,
                    chapterManager.FinalChapter.Settings.lastWave,
                    victoryShown
                ))
            {
                victoryShown = true;

                ChapterSettings finalChapter =
                    chapterManager.FinalChapter.Settings;

                int victoryStars =
                    GrantChapterReward(
                        chapterManager.FinalChapterIndex,
                        finalChapter
                    );

                if (CountsForRecord)
                {
                    EndlessSave.ClearCheckpoint();
                    EndlessSave.SaveStart(finalChapter.lastWave + 1, RunCarryOver.Capture(chapterManager.FinalChapterIndex));
                }

                victoryScreen.Show(
                    Loc.Get("victory.title"),
                    (Loc.Get("victory.subtitle") + "  " + ChapterCompleteScreen.FormatReward(victoryStars)).TrimEnd()
                );

                yield return new WaitUntil(
                    () =>
                        !victoryScreen.IsShowing
                );

                if (!isRunning)
                {
                    yield break;
                }
            }

            OnWaveCleared?.Invoke(CurrentWave);

            yield return new WaitUntil(
                () =>
                    !FreeSpinScreen.IsAnyShowing
            );

            if (!isRunning)
            {
                yield break;
            }

            if (shopManager != null)
            {
                shopManager.OpenShop();

                yield return new WaitUntil(
                    () =>
                        !shopManager.IsShopOpen
                );
            }
            else
            {
                Debug.LogWarning(
                    "⚠️ Không tìm thấy ShopManager! " +
                    "Wave sẽ tiếp tục bình thường."
                );
            }

            if (!isRunning)
            {
                yield break;
            }

            CurrentWave++;
        }
    }

    private int GrantChapterReward(int chapterIndex, ChapterSettings chapter)
    {
        if (!CountsForRecord)
            return 0;

        if (!ChapterProgress.MarkCompleted(chapterIndex))
            return 0;

        StarWallet.Add(chapter.starReward);
        return chapter.starReward;
    }

    private IEnumerator WaitForAllMeteorsCleared()
    {
        while (isRunning)
        {
            if (meteorSpawner.CurrentMeteorCount <= 0)
            {
                yield break;
            }

            yield return null;
        }
    }

    private int CalculateMeteorCount()
    {
        return GetMeteorCount(
            CurrentWave,
            startingMeteorCount,
            extraMeteorPerWave
        );
    }

    private float CalculateSpawnInterval()
    {
        return GetSpawnInterval(
            CurrentWave,
            startingSpawnInterval,
            intervalDecreasePerWave,
            minimumSpawnInterval
        );
    }

    public static int GetMeteorCount(
        int wave,
        int startingCount,
        int extraPerWave
    )
    {
        return
            startingCount +
            (wave - 1) *
            extraPerWave;
    }

    public static float GetSpawnInterval(
        int wave,
        float startingInterval,
        float decreasePerWave,
        float minimumInterval
    )
    {
        float interval =
            startingInterval -
            (wave - 1) *
            decreasePerWave;

        return Mathf.Max(
            interval,
            minimumInterval
        );
    }

    public static bool IsBossWaveNumber(
        int wave,
        int bossWaveInterval
    )
    {
        return
            bossWaveInterval > 0 &&
            wave % bossWaveInterval == 0;
    }

    public void StopWaves()
    {
        if (!isRunning)
            return;

        isRunning = false;

        if (waveCoroutine != null)
        {
            StopCoroutine(
                waveCoroutine
            );

            waveCoroutine = null;
        }

        if (volcano != null)
        {
            volcano.StopWave();
        }

        if (meteorSpawner != null)
        {
            meteorSpawner.StopSpawning();
        }

        OnWaveEnded?.Invoke();
    }

    private ChapterSettings ChapterOfWave(int wave)
    {
        if (chapterManager == null)
            return null;

        ChapterData chapter = chapterManager.GetChapter(chapterManager.IndexOfWave(wave));
        return chapter != null ? chapter.Settings : null;
    }
}
