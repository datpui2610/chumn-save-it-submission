public enum SkinPerk
{
    None,
    ShipExtraHealth,
    FreeUpgradeEvery5,
    CoinsPerWave,
    MoveSpeed,
    SlashDamage,
    StartWithGun,
}

public static class SkinPerks
{
    public const int ExtraShipHealth = 10;
    public const int FreeUpgradeEvery = 5;
    public const int CoinsPerWave = 20;
    public const int SlashBonus = 1;
    public const float MoveSpeedMultiplier = 1.1f;

    public static SkinPerk For(string skinId)
    {
        switch (skinId)
        {
            case "ship_ember": return SkinPerk.ShipExtraHealth;
            case "ship_ocean": return SkinPerk.FreeUpgradeEvery5;
            case "ship_gold": return SkinPerk.CoinsPerWave;
            case "chumn_ember": return SkinPerk.MoveSpeed;
            case "chumn_mint": return SkinPerk.SlashDamage;
            case "chumn_violet": return SkinPerk.StartWithGun;
            default: return SkinPerk.None;
        }
    }

    public static string DescriptionKey(string skinId)
    {
        return "skin." + skinId + ".perk";
    }

    public static bool IsFreeUpgradeWave(int wave)
    {
        return wave > 0 && wave % FreeUpgradeEvery == 0;
    }

    public static int PickFreeUpgrade(bool[] available, float roll01)
    {
        if (available == null)
            return -1;

        int count = 0;
        foreach (bool a in available)
            if (a) count++;

        if (count == 0)
            return -1;

        int k = UnityEngine.Mathf.Clamp((int)(roll01 * count), 0, count - 1);
        for (int i = 0; i < available.Length; i++)
        {
            if (!available[i])
                continue;
            if (k == 0)
                return i;
            k--;
        }
        return -1;
    }
}
