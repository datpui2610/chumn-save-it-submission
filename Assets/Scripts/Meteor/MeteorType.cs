using UnityEngine;

public class MeteorType : MonoBehaviour
{
    public enum Type
    {
        Small,
        Normal,
        Big,
        Boss
    }

    [Header("Meteor Type")]
    public Type meteorType = Type.Normal;

    [Header("Base Stats")]
    public int baseHealth;
    public int baseImpactDamage;
    public float baseSpeedMultiplier;

    [Header("Runtime Stats")]
    public int health;
    public int impactDamage;
    public float speedMultiplier;

    public void ApplyBaseStats()
    {
        switch (meteorType)
        {
            case Type.Small:

                baseHealth = 1;
                baseImpactDamage = 1;
                baseSpeedMultiplier = 1.5f;

                break;

            case Type.Normal:

                baseHealth = 2;
                baseImpactDamage = 1;
                baseSpeedMultiplier = 1f;

                break;

            case Type.Big:

                baseHealth = 3;
                baseImpactDamage = 3;
                baseSpeedMultiplier = 0.7f;

                break;

            case Type.Boss:

                baseHealth = 15;
                baseImpactDamage = 20;
                baseSpeedMultiplier = 0.3f;

                break;
        }

        health =
            baseHealth;

        impactDamage =
            baseImpactDamage;

        speedMultiplier =
            baseSpeedMultiplier;
    }

    public void ApplyDifficulty(
        DifficultyManager difficultyManager,
        int wave
    )
    {
        if (difficultyManager == null)
        {
            ApplyBaseStats();
            return;
        }

        wave =
            Mathf.Max(
                wave,
                1
            );

        health =
            difficultyManager.GetHealth(
                baseHealth,
                wave
            );

        impactDamage =
            difficultyManager.GetDamage(
                baseImpactDamage,
                wave
            );

        speedMultiplier =
            difficultyManager.GetSpeedMultiplier(
                baseSpeedMultiplier,
                wave
            );
    }
}
