using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class ChapterAssetsTests
{
    private const string SetupHint = " — chạy Tools > Chumn Chapter > Setup Chapters";
    private static readonly string[] Paths =
    {
        "Assets/Data/Chapters/Chapter1_Belt.asset",
        "Assets/Data/Chapters/Chapter2_Atmosphere.asset",
        "Assets/Data/Chapters/Chapter3_Landing.asset",
    };

    private static ChapterData Load(int index)
    {
        ChapterData data = AssetDatabase.LoadAssetAtPath<ChapterData>(Paths[index]);
        Assert.IsNotNull(data, "Thiếu " + Paths[index] + SetupHint);
        return data;
    }

    [Test]
    public void ChapterFiles_Exist()
    {
        for (int i = 0; i < Paths.Length; i++)
            Load(i);
    }

    [Test]
    public void ChapterFiles_AreContiguous()
    {
        ChapterSettings belt = Load(0).Settings;
        ChapterSettings atmosphere = Load(1).Settings;

        Assert.AreEqual(1, belt.firstWave, "Chương 1 bắt đầu ở Wave 1");
        Assert.AreEqual(10, belt.lastWave);
        Assert.AreEqual(belt.lastWave + 1, atmosphere.firstWave, "Chương 2 nối tiếp chương 1");
        Assert.AreEqual(20, atmosphere.lastWave);

        ChapterSettings landing = Load(2).Settings;
        Assert.AreEqual(atmosphere.lastWave + 1, landing.firstWave, "Chương 3 nối tiếp chương 2");
        Assert.AreEqual(30, landing.lastWave);
    }

    [Test]
    public void ChapterFiles_MatchDefaults()
    {
        ChapterSettings[] defaults = ChapterSettings.CreateDefaults();

        for (int i = 0; i < Paths.Length; i++)
        {
            ChapterSettings actual = Load(i).Settings;
            ChapterSettings expected = defaults[i];
            string where = Paths[i] + ": ";

            Assert.AreEqual(expected.chapterNumber, actual.chapterNumber, where + "chapterNumber");
            Assert.AreEqual(expected.title, actual.title, where + "title");
            Assert.AreEqual(expected.storyLine, actual.storyLine, where + "storyLine");
            Assert.AreEqual(expected.meteorTint, actual.meteorTint, where + "meteorTint");
            Assert.AreEqual(expected.bossTint, actual.bossTint, where + "bossTint");
            Assert.AreEqual(expected.fireTrail, actual.fireTrail, where + "fireTrail");
            Assert.AreEqual(expected.windEnabled, actual.windEnabled, where + "windEnabled");
            Assert.AreEqual(expected.windStartAngle, actual.windStartAngle, 0.001f, where + "windStartAngle");
            Assert.AreEqual(expected.windEndAngle, actual.windEndAngle, 0.001f, where + "windEndAngle");
            Assert.AreEqual(expected.victoryTitle, actual.victoryTitle, where + "victoryTitle");
            Assert.AreEqual(expected.victorySubtitle, actual.victorySubtitle, where + "victorySubtitle");
            Assert.AreEqual(expected.startCoins, actual.startCoins, where + "startCoins");
            Assert.AreEqual(expected.starReward, actual.starReward, where + "starReward");
            Assert.AreEqual(expected.volcanoEnabled, actual.volcanoEnabled, where + "volcanoEnabled");
            Assert.AreEqual(expected.eruptionsAtStart, actual.eruptionsAtStart, where + "eruptionsAtStart");
            Assert.AreEqual(expected.eruptionsAtEnd, actual.eruptionsAtEnd, where + "eruptionsAtEnd");
            Assert.AreEqual(expected.stonesPerEruption, actual.stonesPerEruption, where + "stonesPerEruption");
            Assert.AreEqual(expected.cameraSize, actual.cameraSize, 0.001f, where + "cameraSize");
            Assert.AreEqual(4, actual.schemaVersion, where + "schemaVersion (chạy Setup Chapters để bổ sung số mới)");
        }
    }

    [Test]
    public void Chapter1_UsesCurrentBackground()
    {
        Assert.IsNotNull(Load(0).Settings.background, "Chương 1 phải giữ ảnh nền đang có" + SetupHint);
    }

    private static Color MeanColor(string path)
    {
        var texture = new Texture2D(2, 2);
        Assert.IsTrue(texture.LoadImage(System.IO.File.ReadAllBytes(path)), "Không đọc được " + path);
        Color32[] pixels = texture.GetPixels32();
        Object.DestroyImmediate(texture);

        double r = 0, g = 0, b = 0;
        foreach (Color32 p in pixels) { r += p.r; g += p.g; b += p.b; }
        return new Color((float)(r / pixels.Length / 255.0), (float)(g / pixels.Length / 255.0), (float)(b / pixels.Length / 255.0));
    }

    [Test]
    public void Chapter2Background_BridgesChapter1And3()
    {
        Color chapter1 = MeanColor("Assets/Art/Backgrounds/Background 1.png");
        Color chapter2 = MeanColor("Assets/Art/Backgrounds/chapter2_atmosphere.png");
        Color chapter3 = MeanColor("Assets/Art/Backgrounds/chapter3_landing.png");

        float Purple(Color c) => c.b / Mathf.Max(c.r, 0.001f);
        Assert.Greater(Purple(chapter2), Purple(chapter3), "Nền chương 2 phải tím hơn chương 3 (nối chương 1 → chương 3) — chạy WORKING/chapter2-grade_v01.ps1");
        Assert.Less(Purple(chapter2), Purple(chapter1), "Nền chương 2 phải đỏ hơn chương 1");
        Assert.LessOrEqual(chapter2.grayscale, chapter3.grayscale, "Nền chương 2 không được sáng hơn nền chương 3");
    }
}
