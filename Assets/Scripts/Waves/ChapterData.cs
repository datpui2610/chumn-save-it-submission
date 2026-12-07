using System;
using UnityEngine;

[Serializable]
public class ChapterSettings
{
    public int chapterNumber = 1;
    public string title = "";
    public string storyLine = "";
    public int firstWave = 1;
    public int lastWave = 10;

    [Header("Run")]
    public int startCoins = 0;
    public int starReward = 100;
    public int schemaVersion = 1;
    public float cameraSize = 0f;

    [Header("Look")]
    public Sprite background;
    public Color backgroundTint = Color.white;
    public Color meteorTint = Color.white;
    public Color bossTint = Color.white;
    public bool fireTrail;

    [Header("Wind")]
    public bool windEnabled;
    public float windStartAngle;
    public float windEndAngle;

    [Header("Volcano (chương 3)")]
    public bool volcanoEnabled;
    public int eruptionsAtStart = 1;
    public int eruptionsAtEnd = 3;
    public int stonesPerEruption = 4;

    [Header("Victory (chỉ chương cuối dùng)")]
    public string victoryTitle = "";
    public string victorySubtitle = "";

    public static ChapterSettings[] CreateDefaults()
    {
        return new[]
        {
            new ChapterSettings
            {
                chapterNumber = 1,
                title = "ASTEROID BELT",
                storyLine = "",
                firstWave = 1,
                lastWave = 10,
                schemaVersion = 4,
                cameraSize = 18.8f,
                backgroundTint = BackgroundManager.DefaultTint,
                meteorTint = Color.white,
                bossTint = Color.white,
            },
            new ChapterSettings
            {
                chapterNumber = 2,
                title = "ATMOSPHERE",
                storyLine = "The ship dives into a new planet's atmosphere. Hold on!",
                firstWave = 11,
                lastWave = 20,
                schemaVersion = 4,
                cameraSize = 21f,
                startCoins = 0,
                starReward = 150,
                backgroundTint = new Color(0.85f, 0.5f, 0.42f, 1f),
                meteorTint = new Color(1f, 0.72f, 0.5f, 1f),
                bossTint = new Color(1f, 0.55f, 0.4f, 1f),
                fireTrail = true,
                windEnabled = true,
                windStartAngle = 10f,
                windEndAngle = 25f,
                victoryTitle = "THEY MADE IT!",
                victorySubtitle = "The evacuation ship is safe",
            },
            new ChapterSettings
            {
                chapterNumber = 3,
                title = "LANDING",
                storyLine = "Touchdown on a new planet. Hold out until everyone is off the ship!",
                firstWave = 21,
                lastWave = 30,
                schemaVersion = 4,
                cameraSize = 23f,
                startCoins = 0,
                starReward = 200,
                backgroundTint = new Color(0.55f, 0.32f, 0.3f, 1f),
                meteorTint = new Color(0.75f, 0.55f, 0.5f, 1f),
                bossTint = new Color(0.85f, 0.4f, 0.3f, 1f),
                fireTrail = true,
                volcanoEnabled = true,
                victoryTitle = "THEY MADE IT!",
                victorySubtitle = "The evacuation ship is safe",
            },
        };
    }
}

[CreateAssetMenu(menuName = "Chumn/Chapter Data")]
public class ChapterData : ScriptableObject
{
    [SerializeField] private ChapterSettings settings = new ChapterSettings();

    public ChapterSettings Settings => settings;

    public static ChapterData Create(ChapterSettings settings)
    {
        ChapterData data = CreateInstance<ChapterData>();
        data.settings = settings;
        data.name = "Chapter" + settings.chapterNumber;
        return data;
    }
}
