using UnityEngine;

public struct SaveSlotSummary
{
    public bool hasData;
    public int chapter;
    public int stars;
    public int bestWave;

    public static SaveSlotSummary Load(int slot, int chapterCount)
    {
        int mask = PlayerPrefs.GetInt(GameSave.SlotKey(slot, ChapterProgress.CompletedKey), 0);
        return new SaveSlotSummary
        {
            hasData = GameSave.HasData(slot),
            chapter = GetChapter(mask, chapterCount),
            stars = PlayerPrefs.GetInt(GameSave.SlotKey(slot, StarWallet.BalanceKey), 0),
            bestWave = PlayerPrefs.GetInt(GameSave.SlotKey(slot, GameSave.BestWaveName), 0),
        };
    }

    public static int GetChapter(int completedMask, int chapterCount)
    {
        int chapter = 1;
        while (chapter < chapterCount && (completedMask & (1 << (chapter - 1))) != 0)
            chapter++;

        return chapter;
    }
}
