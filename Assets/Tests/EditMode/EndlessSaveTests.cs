using NUnit.Framework;

public class EndlessSaveTests
{
    private const int FinalLastWave = 30;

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

    private static RunCarryOver.Snapshot Snap(int coins, int gunLevel)
    {
        return new RunCarryOver.Snapshot { chapterIndex = 2, coins = coins, gunLevel = gunLevel, itemLevels = new[] { 1, 2, 3 } };
    }

    [Test]
    public void ShouldSave_OnlyPastFinalChapter_AndWhenRunCounts()
    {
        Assert.IsFalse(EndlessSave.ShouldSave(30, FinalLastWave, true));
        Assert.IsTrue(EndlessSave.ShouldSave(31, FinalLastWave, true));
        Assert.IsTrue(EndlessSave.ShouldSave(45, FinalLastWave, true));
        Assert.IsFalse(EndlessSave.ShouldSave(45, FinalLastWave, false));
    }

    [Test]
    public void NoSave_ResumesAtFirstEndlessWave()
    {
        Assert.IsFalse(EndlessSave.HasCheckpoint);
        Assert.AreEqual(31, EndlessSave.GetResumeWave(FinalLastWave));
        Assert.IsFalse(EndlessSave.TryGetResume(FinalLastWave, out _, out _));
    }

    [Test]
    public void Checkpoint_IsPreferredOverStart_AndKeepsSnapshot()
    {
        EndlessSave.SaveStart(31, Snap(100, 1));
        EndlessSave.SaveCheckpoint(37, Snap(450, 3));

        Assert.IsTrue(EndlessSave.HasCheckpoint);
        Assert.AreEqual(37, EndlessSave.GetResumeWave(FinalLastWave));
        Assert.IsTrue(EndlessSave.TryGetResume(FinalLastWave, out int wave, out RunCarryOver.Snapshot snapshot));
        Assert.AreEqual(37, wave);
        Assert.AreEqual(450, snapshot.coins);
        Assert.AreEqual(3, snapshot.gunLevel);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, snapshot.itemLevels);
    }

    [Test]
    public void ClearCheckpoint_FallsBackToStartOfEndless()
    {
        EndlessSave.SaveStart(31, Snap(100, 1));
        EndlessSave.SaveCheckpoint(37, Snap(450, 3));

        EndlessSave.ClearCheckpoint();

        Assert.IsFalse(EndlessSave.HasCheckpoint);
        Assert.AreEqual(31, EndlessSave.GetResumeWave(FinalLastWave));
        Assert.IsTrue(EndlessSave.TryGetResume(FinalLastWave, out int wave, out RunCarryOver.Snapshot snapshot));
        Assert.AreEqual(31, wave);
        Assert.AreEqual(100, snapshot.coins);
    }

    [Test]
    public void CheckpointInsideChapters_IsIgnored()
    {
        EndlessSave.SaveCheckpoint(25, Snap(450, 3));

        Assert.AreEqual(31, EndlessSave.GetResumeWave(FinalLastWave));
    }

    [Test]
    public void ResetProgress_AndOtherSlot_DoNotShareEndlessSave()
    {
        EndlessSave.SaveCheckpoint(37, Snap(450, 3));

        GameSave.ClearAll();

        Assert.IsFalse(EndlessSave.HasCheckpoint);
        Assert.IsFalse(EndlessSave.TryGetResume(FinalLastWave, out _, out _));
    }

    [Test]
    public void SelectEndless_MarksRunAsEndless_AndSelectClearsIt()
    {
        ChapterRun.SelectEndless(2);
        Assert.IsTrue(ChapterRun.IsEndless);
        Assert.AreEqual(2, ChapterRun.Selected);

        ChapterRun.Select(1);
        Assert.IsFalse(ChapterRun.IsEndless);

        ChapterRun.SelectEndless(2);
        ChapterRun.Clear();
        Assert.IsFalse(ChapterRun.IsEndless);
        Assert.IsFalse(ChapterRun.IsSelected);
    }

    [Test]
    public void EndlessButton_ShowsOnlyAfterFinalChapter_WithResumeWave()
    {
        Assert.IsFalse(ChapterSelectPanel.IsEndlessUnlocked(2));
        ChapterProgress.MarkCompleted(0);
        ChapterProgress.MarkCompleted(1);
        Assert.IsFalse(ChapterSelectPanel.IsEndlessUnlocked(2));
        ChapterProgress.MarkCompleted(2);
        Assert.IsTrue(ChapterSelectPanel.IsEndlessUnlocked(2));

        StringAssert.Contains("31", ChapterSelectPanel.GetEndlessLabel(31));
        StringAssert.Contains("37", ChapterSelectPanel.GetEndlessLabel(37));
    }
}
