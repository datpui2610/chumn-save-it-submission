using UnityEngine;
using TMPro;

public class WaveUI : MonoBehaviour
{
    [Header("References")]
    public WaveManager waveManager;
    public TMP_Text waveText;
    public TMP_Text meteorText;

    private int lastWave = -1;
    private int lastMeteorCount = -1;
    private CanvasGroup hudGroup;

    private ShopManager shop;

    public static float GetHudAlpha(bool chapterCardPlaying, bool shopOpen)
    {
        return chapterCardPlaying || shopOpen ? 0f : 1f;
    }

    private void Awake()
    {
        shop = FindAnyObjectByType<ShopManager>();

        Transform hud = waveText != null ? waveText.transform.parent : null;
        if (hud == null)
            return;

        hudGroup = hud.GetComponent<CanvasGroup>();
        if (hudGroup == null)
            hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
    }

    private void OnEnable() { Loc.Changed += RedrawWaveText; }
    private void OnDisable() { Loc.Changed -= RedrawWaveText; }
    private void RedrawWaveText()
    {
        if (waveText != null && lastWave >= 0)
            waveText.text = Loc.Format("hud.wave", lastWave);
    }

    private void Update()
    {
        if (waveManager == null)
            return;

        if (hudGroup != null)
        {
            ChapterManager chapters = waveManager.AttachedChapters;
            bool cardPlaying = chapters != null && chapters.Card != null && chapters.Card.IsPlaying;
            hudGroup.alpha = GetHudAlpha(cardPlaying, shop != null && shop.IsShopOpen);
        }

        int currentWave =
            waveManager.CurrentWave;

        int currentMeteorCount =
            waveManager.CurrentMeteorCount;

        int totalMeteorCount =
            waveManager.TotalMeteorCount;

        if (totalMeteorCount <= 0)
            return;

        if (currentWave != lastWave)
        {
            lastWave =
                currentWave;

            if (waveText != null)
            {
                waveText.text = Loc.Format("hud.wave", currentWave);
            }

            if (meteorText != null)
            {
                meteorText.text =
                    FormatMeteorCount(
                        totalMeteorCount,
                        totalMeteorCount
                    );
            }

            lastMeteorCount =
                totalMeteorCount;

            return;
        }

        if (meteorText != null &&
            currentMeteorCount != lastMeteorCount)
        {
            lastMeteorCount =
                currentMeteorCount;

            meteorText.text =
                FormatMeteorCount(
                    currentMeteorCount,
                    totalMeteorCount
                );
        }
    }

    public static string FormatMeteorCount(int current, int total)
    {
        return current + " / " + total;
    }
}