using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class GameOverStatsUI : MonoBehaviour
{
    [SerializeField] private Color recordColor = new Color(1f, 0.85f, 0.2f, 1f);

    private void OnEnable()
    {
        TMP_Text statsText =
            GetComponent<TMP_Text>();

        WaveManager waveManager =
            FindAnyObjectByType<WaveManager>();

        int wave =
            waveManager != null
                ? waveManager.CurrentWave
                : 0;

        string stats =
            "WAVE " +
            wave +
            "   |   BEST " +
            HighScore.BestWave;

        if (HighScore.IsNewRecord(wave))
        {
            stats =
                "<size=140%><color=#" +
                ColorUtility.ToHtmlStringRGB(recordColor) +
                ">NEW RECORD!</color></size>\n" +
                stats;
        }

        statsText.text =
            stats;
    }
}
