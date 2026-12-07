using UnityEngine;

public static class ReviveRules
{
    public const int AdRevivesPerRun = 1;
    public const int MaxStarRevives = 2;
    public const int FirstStarCost = 30;
    public const float HealthFraction = 0.5f;
    public const float InvulnerableSeconds = 2f;
    public const float AdSeconds = 3f;

    public static int GetStarCost(int starRevivesUsed)
    {
        return FirstStarCost * (Mathf.Max(0, starRevivesUsed) + 1);
    }

    public static bool CanReviveWithStar(int starRevivesUsed, int balance)
    {
        return starRevivesUsed < MaxStarRevives && balance >= GetStarCost(starRevivesUsed);
    }

    public static bool CanReviveWithAd(int adRevivesUsed)
    {
        return adRevivesUsed < AdRevivesPerRun;
    }

    public static int GetReviveHealth(int maxHealth)
    {
        return Mathf.Max(1, Mathf.CeilToInt(maxHealth * HealthFraction));
    }

    public static int GetMissingStars(int starRevivesUsed, int balance)
    {
        return Mathf.Max(0, GetStarCost(starRevivesUsed) - balance);
    }
}
