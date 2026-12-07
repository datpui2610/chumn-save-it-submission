using UnityEngine;

public class DifficultyManager : MonoBehaviour
{
    [Header("Health Scaling")]
    [Min(0f)] public float healthIncreasePerWave = 0.08f;
    [Min(1f)] public float maxHealthMultiplier = 2.5f;

    [Header("Damage Scaling")]
    [Min(1)] public int extraDamageEveryWaves = 5;
    [Min(0)] public int maxExtraDamage = 2;

    [Header("Speed Scaling")]
    [Min(0f)] public float speedIncreasePerWave = 0.02f;
    [Min(1f)] public float maxSpeedMultiplier = 1.5f;

    public int GetHealth(int baseHealth, int wave)
    {
        wave = Mathf.Max(1, wave);
        baseHealth = Mathf.Max(1, baseHealth);

        float multiplier =
            1f + (wave - 1) * healthIncreasePerWave;

        multiplier = Mathf.Min(
            multiplier,
            maxHealthMultiplier
        );

        return Mathf.Max(
            1,
            Mathf.RoundToInt(baseHealth * multiplier)
        );
    }

    public int GetDamage(int baseDamage, int wave)
    {
        wave = Mathf.Max(1, wave);
        baseDamage = Mathf.Max(1, baseDamage);

        int extraDamage =
            (wave - 1) / extraDamageEveryWaves;

        extraDamage = Mathf.Min(
            extraDamage,
            maxExtraDamage
        );

        return baseDamage + extraDamage;
    }

    public float GetSpeedMultiplier(float baseMultiplier, int wave)
    {
        wave = Mathf.Max(1, wave);
        baseMultiplier = Mathf.Max(0f, baseMultiplier);

        float difficultyMultiplier =
            1f + (wave - 1) * speedIncreasePerWave;

        difficultyMultiplier = Mathf.Min(
            difficultyMultiplier,
            maxSpeedMultiplier
        );

        return baseMultiplier * difficultyMultiplier;
    }
}
