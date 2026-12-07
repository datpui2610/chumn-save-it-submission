using UnityEngine;

public static class IntroState
{
    public const string KeyName = "IntroSeen";

    public static string Key => GameSave.SlotKey(KeyName);

    public static bool HasSeen =>
        PlayerPrefs.GetInt(Key, 0) == 1;

    public static void MarkSeen()
    {
        PlayerPrefs.SetInt(
            Key,
            1
        );

        PlayerPrefs.Save();
    }

    public static void ResetSeen()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
