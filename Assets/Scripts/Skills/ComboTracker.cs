using System;
using UnityEngine;

public class ComboTracker : MonoBehaviour
{
    public const float HoldTime = 3f;

    public static ComboTracker Instance { get; private set; }

    public int Count { get; private set; }
    public float Multiplier { get; private set; } = 1f;

    public event Action OnChanged;

    private float sinceLastKill;
    private WaveManager waveManager;

    public static float GetMultiplier(int combo, int level)
    {
        float tier = combo >= 20 ? 3f : combo >= 10 ? 2f : combo >= 5 ? 1.5f : 1f;
        float cap = level >= 3 ? 3f : level == 2 ? 2f : level == 1 ? 1.5f : 1f;
        return Mathf.Min(tier, cap);
    }

    public static bool ShouldExpire(float sinceLastKill)
    {
        return sinceLastKill >= HoldTime;
    }

    public static int ApplyMultipliers(int reward, float combo, float doubler)
    {
        return Mathf.RoundToInt(reward * combo * doubler);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        MeteorHealth.OnAnyKilled += HandleKilled;
        MeteorHealth.OnAnyImpact += HandleImpact;
    }

    private void OnDisable()
    {
        MeteorHealth.OnAnyKilled -= HandleKilled;
        MeteorHealth.OnAnyImpact -= HandleImpact;
    }

    private void Start()
    {
        waveManager = FindAnyObjectByType<WaveManager>();
        if (waveManager != null)
        {
            waveManager.OnWaveStarted += HandleWaveStarted;
        }
    }

    private void OnDestroy()
    {
        if (waveManager != null)
        {
            waveManager.OnWaveStarted -= HandleWaveStarted;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (Count == 0)
            return;

        sinceLastKill += Time.deltaTime;
        if (ShouldExpire(sinceLastKill))
        {
            ResetCombo();
        }
    }

    private static int GetLevel()
    {
        return ShopCatalog.Instance != null ? ShopCatalog.Instance.GetLevel(ShopItemId.Combo) : 0;
    }

    private void HandleKilled(MeteorHealth meteor)
    {
        int level = GetLevel();
        if (level <= 0)
            return;

        Count++;
        sinceLastKill = 0f;
        Multiplier = GetMultiplier(Count, level);
        OnChanged?.Invoke();
    }

    private void HandleImpact(MeteorHealth meteor)
    {
        ResetCombo();
    }

    private void HandleWaveStarted(int wave)
    {
        ResetCombo();
    }

    public void ResetCombo()
    {
        sinceLastKill = 0f;
        if (Count == 0 && Mathf.Approximately(Multiplier, 1f))
            return;

        Count = 0;
        Multiplier = 1f;
        OnChanged?.Invoke();
    }
}
