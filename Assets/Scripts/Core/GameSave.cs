using System;
using UnityEngine;

public static class GameSave
{
    public const int SlotCount = 3;
    public const string BestWaveName = "BestWave";
    public const string SlotStartedName = "SlotStarted";
    private const string SlotIndexName = "SaveSlot";

    public static string Prefix { get; set; } = "";

    public static event Action SlotChanged;

    private static readonly string[] AllKeys =
    {
        "ChaptersCompleted", "StarBalance", "StarMilestone", "SkinsOwned", "SkinEquipped_Chumn", "SkinEquipped_Ship",
        RunCarryOver.SaveKeyName, RunCarryOver.BonusCoinsKeyName, CheatCodes.UsedKeyName, SlotStartedName,
        EndlessSave.CheckpointKeyName, EndlessSave.StartKeyName
    };

    public static int Slot => Mathf.Clamp(PlayerPrefs.GetInt(Key(SlotIndexName), 0), 0, SlotCount - 1);

    public static string Key(string name)
    {
        return Prefix + name;
    }

    public static string SlotKey(string name)
    {
        return SlotKey(Slot, name);
    }

    public static string SlotKey(int slot, string name)
    {
        return Key(slot == 0 ? name : "Slot" + (slot + 1) + "_" + name);
    }

    public static void SelectSlot(int slot)
    {
        PlayerPrefs.SetInt(Key(SlotIndexName), Mathf.Clamp(slot, 0, SlotCount - 1));
        PlayerPrefs.Save();
        SlotChanged?.Invoke();
    }

    public static bool HasData(int slot)
    {
        if (PlayerPrefs.HasKey(SlotKey(slot, BestWaveName)))
            return true;

        foreach (string name in AllKeys)
        {
            if (PlayerPrefs.HasKey(SlotKey(slot, name)))
                return true;
        }

        return false;
    }

    public static bool HasAnyData()
    {
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (HasData(slot))
                return true;
        }

        return false;
    }

    public static void StartNew(int slot)
    {
        DeleteSlot(slot);
        PlayerPrefs.SetInt(SlotKey(slot, SlotStartedName), 1);
        SelectSlot(slot);
    }

    public static void DeleteSlot(int slot)
    {
        foreach (string name in AllKeys)
            PlayerPrefs.DeleteKey(SlotKey(slot, name));

        PlayerPrefs.DeleteKey(SlotKey(slot, BestWaveName));
        PlayerPrefs.DeleteKey(SlotKey(slot, IntroState.KeyName));
        PlayerPrefs.Save();
        SlotChanged?.Invoke();
    }

    public static void DeleteAllSlots()
    {
        for (int slot = 0; slot < SlotCount; slot++)
            DeleteSlot(slot);

        PlayerPrefs.DeleteKey(Key(SlotIndexName));
        PlayerPrefs.Save();
    }

    public static void ClearAll()
    {
        foreach (string name in AllKeys)
            PlayerPrefs.DeleteKey(SlotKey(name));

        PlayerPrefs.Save();
    }
}
