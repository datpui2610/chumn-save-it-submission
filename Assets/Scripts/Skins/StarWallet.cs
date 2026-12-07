using UnityEngine;

public static class StarWallet
{
    public const int MilestoneStep = 10;
    public const int MilestoneReward = 50;
    public const int WaveReward = 2;
    public const int BossWaveReward = 5;

    public static int GetWaveReward(bool bossWave)
    {
        return bossWave ? BossWaveReward : WaveReward;
    }

    public const string BalanceKey = "StarBalance";
    private const string MilestoneKey = "StarMilestone";

    public static int Balance => PlayerPrefs.GetInt(GameSave.SlotKey(BalanceKey), 0);

    public static void Add(int amount)
    {
        if (amount <= 0)
            return;

        PlayerPrefs.SetInt(GameSave.SlotKey(BalanceKey), Balance + amount);
        PlayerPrefs.Save();
    }

    public static bool CanAfford(int price)
    {
        return price >= 0 && Balance >= price;
    }

    public static bool TrySpend(int amount)
    {
        if (!CanAfford(amount))
            return false;

        PlayerPrefs.SetInt(GameSave.SlotKey(BalanceKey), Balance - amount);
        PlayerPrefs.Save();
        return true;
    }

    public static int GetNewMilestones(int claimedWave, int bestWave)
    {
        return Mathf.Max(0, bestWave / MilestoneStep - claimedWave / MilestoneStep);
    }

    public static int AwardMilestones(int bestWave)
    {
        int claimed = PlayerPrefs.GetInt(GameSave.SlotKey(MilestoneKey), 0);
        int count = GetNewMilestones(claimed, bestWave);
        if (count <= 0)
            return 0;

        PlayerPrefs.SetInt(GameSave.SlotKey(MilestoneKey), bestWave / MilestoneStep * MilestoneStep);
        int stars = count * MilestoneReward;
        Add(stars);
        return stars;
    }

    public static string FormatBalance(int balance)
    {
        return Loc.Format("common.star_balance", balance);
    }
}
