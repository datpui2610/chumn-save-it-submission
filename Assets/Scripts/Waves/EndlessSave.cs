using System;
using UnityEngine;

public static class EndlessSave
{
    public const string CheckpointKeyName = "EndlessCheckpoint";
    public const string StartKeyName = "EndlessStart";

    [Serializable]
    private class Entry
    {
        public int wave;
        public RunCarryOver.Snapshot snapshot;
    }

    public static bool HasCheckpoint => Load(CheckpointKeyName) != null;

    public static bool ShouldSave(int wave, int finalLastWave, bool countsForRecord)
    {
        return countsForRecord && wave > finalLastWave;
    }

    public static int GetResumeWave(int finalLastWave)
    {
        Entry checkpoint = Load(CheckpointKeyName);
        return checkpoint != null && checkpoint.wave > finalLastWave ? checkpoint.wave : finalLastWave + 1;
    }

    public static bool TryGetResume(int finalLastWave, out int wave, out RunCarryOver.Snapshot snapshot)
    {
        Entry entry = Load(CheckpointKeyName);
        if (entry == null || entry.wave <= finalLastWave)
            entry = Load(StartKeyName);

        if (entry == null || entry.snapshot == null)
        {
            wave = finalLastWave + 1;
            snapshot = null;
            return false;
        }

        wave = Mathf.Max(entry.wave, finalLastWave + 1);
        snapshot = entry.snapshot;
        return true;
    }

    public static void SaveStart(int wave, RunCarryOver.Snapshot snapshot)
    {
        Store(StartKeyName, wave, snapshot);
    }

    public static void SaveCheckpoint(int wave, RunCarryOver.Snapshot snapshot)
    {
        Store(CheckpointKeyName, wave, snapshot);
    }

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(GameSave.SlotKey(CheckpointKeyName));
        PlayerPrefs.Save();
    }

    private static void Store(string name, int wave, RunCarryOver.Snapshot snapshot)
    {
        if (snapshot == null)
            return;

        PlayerPrefs.SetString(GameSave.SlotKey(name), JsonUtility.ToJson(new Entry { wave = wave, snapshot = snapshot }));
        PlayerPrefs.Save();
    }

    private static Entry Load(string name)
    {
        string json = PlayerPrefs.GetString(GameSave.SlotKey(name), "");
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            Entry entry = JsonUtility.FromJson<Entry>(json);
            return entry != null && entry.snapshot != null ? entry : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
