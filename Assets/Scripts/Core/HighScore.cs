using UnityEngine;

public static class HighScore
{
    private static string BestWaveKey => GameSave.SlotKey(GameSave.BestWaveName);

    public static int BestWave =>
        PlayerPrefs.GetInt(BestWaveKey, 0);

    public static int PreviousBest { get; private set; }

    public static void BeginRun()
    {
        PreviousBest =
            BestWave;
    }

    public static void ReportWave(int wave)
    {
        if (wave <= BestWave)
            return;

        PlayerPrefs.SetInt(
            BestWaveKey,
            wave
        );

        PlayerPrefs.Save();
    }

    public static bool IsNewRecord(int wave)
    {
        return
            PreviousBest > 0 &&
            wave > PreviousBest;
    }
}
