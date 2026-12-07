using UnityEngine;

public class ShipPassives : MonoBehaviour
{
    private static readonly Color RepairTextColor = new Color(0.4f, 1f, 0.5f, 1f);
    private const float RepairTextHeight = 10f;

    private WaveManager waveManager;
    private PlanetHealth planetHealth;

    public static int GetAutoRepairAmount(int level)
    {
        return 5 * level;
    }

    public static float GetCoinMultiplier(int level)
    {
        return 1f + 0.1f * level;
    }

    public static int ApplyCoinBonus(int reward, int level)
    {
        return Mathf.RoundToInt(reward * GetCoinMultiplier(level));
    }

    private void Start()
    {
        waveManager = FindAnyObjectByType<WaveManager>();
        planetHealth = FindAnyObjectByType<PlanetHealth>();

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
    }

    private void HandleWaveStarted(int wave)
    {
        if (wave < 2 || planetHealth == null || ShopCatalog.Instance == null)
            return;

        int amount = GetAutoRepairAmount(ShopCatalog.Instance.GetLevel(ShopItemId.AutoRepair));
        if (amount <= 0)
            return;

        if (planetHealth.Heal(amount))
        {
            FloatingText.Spawn(
                Loc.Format("float.heal", amount),
                planetHealth.transform.position + Vector3.up * RepairTextHeight,
                RepairTextColor,
                16f
            );
        }
    }
}
