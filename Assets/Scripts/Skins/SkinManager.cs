using UnityEngine;

public static class SkinManager
{
    private const string OwnedKey = "SkinsOwned";
    private const string EquippedKeyPrefix = "SkinEquipped_";

    public static bool Owns(SkinSettings skin)
    {
        if (skin == null)
            return false;

        if (skin.isDefault)
            return true;

        string csv = PlayerPrefs.GetString(GameSave.SlotKey(OwnedKey), "");
        foreach (string id in csv.Split(','))
        {
            if (id == skin.skinId)
                return true;
        }

        return false;
    }

    public static bool Buy(SkinSettings skin)
    {
        if (skin == null || string.IsNullOrEmpty(skin.skinId) || Owns(skin))
            return false;

        if (!StarWallet.TrySpend(skin.price))
            return false;

        string csv = PlayerPrefs.GetString(GameSave.SlotKey(OwnedKey), "");
        PlayerPrefs.SetString(GameSave.SlotKey(OwnedKey), csv.Length == 0 ? skin.skinId : csv + "," + skin.skinId);
        PlayerPrefs.Save();
        return true;
    }

    public static int UnlockAll(SkinSettings[] all)
    {
        if (all == null)
            return 0;

        int unlocked = 0;
        foreach (SkinSettings skin in all)
        {
            if (skin == null || Owns(skin))
                continue;

            StarWallet.Add(skin.price);
            if (Buy(skin))
                unlocked++;
        }

        return unlocked;
    }

    public static bool Equip(SkinSettings skin)
    {
        if (!Owns(skin))
            return false;

        PlayerPrefs.SetString(GameSave.SlotKey(EquippedKeyPrefix + skin.target), skin.skinId);
        PlayerPrefs.Save();
        return true;
    }

    public static string GetEquippedId(SkinTarget target)
    {
        return PlayerPrefs.GetString(GameSave.SlotKey(EquippedKeyPrefix + target), "");
    }

    public static SkinSettings GetEquipped(SkinTarget target, SkinSettings[] all)
    {
        if (all == null)
            return null;

        string id = GetEquippedId(target);
        SkinSettings fallback = null;

        foreach (SkinSettings skin in all)
        {
            if (skin == null || skin.target != target)
                continue;

            if (skin.isDefault && fallback == null)
                fallback = skin;

            if (id.Length > 0 && skin.skinId == id && Owns(skin))
                return skin;
        }

        return fallback;
    }
}
