using NUnit.Framework;
using UnityEngine;

public class ChapterProgressTests
{
    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
    }

    [Test]
    public void Chapter1_AlwaysUnlocked()
    {
        Assert.IsTrue(ChapterProgress.IsUnlocked(0));
        Assert.IsFalse(ChapterProgress.IsUnlocked(1));
        Assert.IsFalse(ChapterProgress.IsUnlocked(-1));
        Assert.IsFalse(ChapterProgress.IsCompleted(-1));
    }

    [Test]
    public void MarkCompleted_UnlocksNext_AndPersists()
    {
        Assert.IsTrue(ChapterProgress.MarkCompleted(0));

        Assert.IsTrue(ChapterProgress.IsCompleted(0));
        Assert.IsTrue(ChapterProgress.IsUnlocked(1));
        Assert.IsFalse(ChapterProgress.IsUnlocked(2));
        Assert.AreEqual(1, PlayerPrefs.GetInt(GameSave.Key("ChaptersCompleted")));
    }

    [Test]
    public void MarkCompleted_SecondTime_ReturnsFalse()
    {
        Assert.IsTrue(ChapterProgress.MarkCompleted(0));
        Assert.IsFalse(ChapterProgress.MarkCompleted(0));
    }

    [Test]
    public void UnlockAll_UnlocksEveryChapter_ButNotCompletesLast()
    {
        ChapterProgress.UnlockAll(3);

        Assert.IsTrue(ChapterProgress.IsUnlocked(2));
        Assert.IsFalse(ChapterProgress.IsCompleted(2));
        Assert.IsTrue(ChapterProgress.IsCompleted(1));
    }

    [Test]
    public void Reset_LocksAgain()
    {
        ChapterProgress.MarkCompleted(0);
        ChapterProgress.Reset();

        Assert.IsFalse(ChapterProgress.IsUnlocked(1));
    }

    [Test]
    public void Key_UsesTestPrefix()
    {
        Assert.AreEqual("Test_X", GameSave.Key("X"));
    }

    [Test]
    public void ChapterRun_SelectAndClear()
    {
        Assert.IsFalse(ChapterRun.IsSelected);
        Assert.AreEqual(-1, ChapterRun.Selected);

        ChapterRun.Select(1);
        Assert.IsTrue(ChapterRun.IsSelected);
        Assert.AreEqual(1, ChapterRun.Selected);

        ChapterRun.Clear();
        Assert.AreEqual(-1, ChapterRun.Selected);
    }
}
