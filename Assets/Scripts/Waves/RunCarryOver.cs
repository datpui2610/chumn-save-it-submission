using System;
using System.Collections.Generic;
using UnityEngine;

public static class RunCarryOver
{
    public const string SaveKeyName = "RunCarryOver";
    public const string BonusCoinsKeyName = "BonusCoins";

    [Serializable]
    private class SaveFile
    {
        public List<Snapshot> chapters = new List<Snapshot>();
    }

    [Serializable]
    public class Snapshot
    {
        public int chapterIndex;
        public int coins;
        public int attackDamageLevel;
        public int attackDamage;
        public int attackSpeedLevel;
        public int moveSpeedLevel;
        public int gunLevel;
        public int[] itemLevels;
    }

    public static void Save(Snapshot snapshot)
    {
        if (snapshot == null)
            return;

        SaveFile file = Load();
        file.chapters.RemoveAll(s => s.chapterIndex == snapshot.chapterIndex);
        file.chapters.Add(snapshot);
        PlayerPrefs.SetString(GameSave.SlotKey(SaveKeyName), JsonUtility.ToJson(file));
        PlayerPrefs.Save();
    }

    public static bool TryGet(int chapterIndex, out Snapshot snapshot)
    {
        snapshot = Load().chapters.Find(s => s.chapterIndex == chapterIndex);
        return snapshot != null;
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(GameSave.SlotKey(SaveKeyName));
    }

    private static SaveFile Load()
    {
        string json = PlayerPrefs.GetString(GameSave.SlotKey(SaveKeyName), "");
        SaveFile file = null;
        try
        {
            file = JsonUtility.FromJson<SaveFile>(json);
        }
        catch (ArgumentException)
        {
        }

        return file != null && file.chapters != null ? file : new SaveFile();
    }

    public static void AddBonusCoins(int amount)
    {
        string key = GameSave.SlotKey(BonusCoinsKeyName);
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + Mathf.Max(0, amount));
        PlayerPrefs.Save();
    }

    public static int TakeBonusCoins()
    {
        string key = GameSave.SlotKey(BonusCoinsKeyName);
        int amount = PlayerPrefs.GetInt(key, 0);
        if (amount > 0)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        return amount;
    }

    public static Snapshot Capture(int chapterIndex)
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        ShopCatalog catalog = ShopCatalog.Instance;
        var snapshot = new Snapshot
        {
            chapterIndex = chapterIndex,
            coins = CoinManager.Instance != null ? CoinManager.Instance.CurrentCoins : 0,
            itemLevels = catalog != null ? catalog.GetLevels() : null,
        };

        if (upgrades != null)
            upgrades.WriteSnapshot(snapshot);

        return snapshot;
    }

    public static void SaveCurrent(int chapterIndex)
    {
        Save(Capture(chapterIndex));
    }

    public static int Apply(Snapshot snapshot)
    {
        if (snapshot == null)
            return 0;

        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.ReadSnapshot(snapshot);
        if (ShopCatalog.Instance != null && snapshot.itemLevels != null)
            ShopCatalog.Instance.SetLevels(snapshot.itemLevels);
        if (CoinManager.Instance != null)
            CoinManager.Instance.SetCoins(snapshot.coins);

        return snapshot.coins;
    }

    public static int RestoreFor(int chapterIndex)
    {
        return TryGet(chapterIndex, out Snapshot snapshot) ? Apply(snapshot) : 0;
    }
}
