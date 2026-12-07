using UnityEngine;

public static class ChapterProgress
{
    public const string CompletedKey = "ChaptersCompleted";
    private const int MaxChapters = 30;

    private static int Mask => PlayerPrefs.GetInt(GameSave.SlotKey(CompletedKey), 0);

    public static bool IsCompleted(int index)
    {
        if (index < 0 || index >= MaxChapters)
            return false;

        return (Mask & (1 << index)) != 0;
    }

    public static bool IsUnlocked(int index)
    {
        if (index < 0 || index >= MaxChapters)
            return false;

        return index == 0 || IsCompleted(index - 1);
    }

    public static bool MarkCompleted(int index)
    {
        if (index < 0 || index >= MaxChapters || IsCompleted(index))
            return false;

        PlayerPrefs.SetInt(GameSave.SlotKey(CompletedKey), Mask | (1 << index));
        PlayerPrefs.Save();
        return true;
    }

    public static void UnlockAll(int chapterCount)
    {
        int mask = Mask;
        for (int i = 0; i < chapterCount - 1 && i < MaxChapters; i++)
            mask |= 1 << i;

        PlayerPrefs.SetInt(GameSave.SlotKey(CompletedKey), mask);
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(GameSave.SlotKey(CompletedKey));
        PlayerPrefs.Save();
    }
}
