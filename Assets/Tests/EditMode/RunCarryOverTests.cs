using NUnit.Framework;
using UnityEngine;

public class RunCarryOverTests
{
    [SetUp]
    public void SetUp() { RunCarryOver.Clear(); }

    [TearDown]
    public void TearDown() { RunCarryOver.Clear(); }

    private static RunCarryOver.Snapshot Sample(int chapter)
    {
        return new RunCarryOver.Snapshot
        {
            chapterIndex = chapter,
            coins = 120,
            attackDamageLevel = 3,
            attackDamage = 3,
            attackSpeedLevel = 2,
            moveSpeedLevel = 1,
            gunLevel = 2,
            itemLevels = new[] { 1, 0, 2, 0, 0, 1, 0, 0, 0 },
        };
    }

    [Test]
    public void Saved_OnlyForThatChapter()
    {
        Assert.IsFalse(RunCarryOver.TryGet(1, out _), "Chưa lưu gì");

        RunCarryOver.Save(Sample(1));
        Assert.IsTrue(RunCarryOver.TryGet(1, out RunCarryOver.Snapshot got));
        Assert.AreEqual(120, got.coins);
        Assert.AreEqual(2, got.gunLevel);
        Assert.IsFalse(RunCarryOver.TryGet(2, out _), "Vào chương khác → không dùng bản chụp này");
    }

    [Test]
    public void StaysForRestart_ClearRemoves()
    {
        RunCarryOver.Save(Sample(1));
        Assert.IsTrue(RunCarryOver.TryGet(1, out _));
        Assert.IsTrue(RunCarryOver.TryGet(1, out _), "Đọc lại được (CHƠI LẠI dùng lại đồ lúc vào chương)");

        RunCarryOver.Clear();
        Assert.IsFalse(RunCarryOver.TryGet(1, out _));
    }

    [Test]
    public void EachChapter_KeepsItsOwnSave()
    {
        RunCarryOver.Save(Sample(1));
        RunCarryOver.Snapshot third = Sample(2);
        third.coins = 900;
        RunCarryOver.Save(third);

        RunCarryOver.TryGet(1, out RunCarryOver.Snapshot a);
        RunCarryOver.TryGet(2, out RunCarryOver.Snapshot b);
        Assert.AreEqual(120, a.coins, "Lưu chương 3 không xóa đồ của chương 2");
        Assert.AreEqual(900, b.coins);

        third.coins = 50;
        RunCarryOver.Save(third);
        RunCarryOver.TryGet(2, out b);
        Assert.AreEqual(50, b.coins, "Chơi lại thì ghi theo lần mới nhất");
    }

    [Test]
    public void Saved_InPlayerPrefs_SurvivesQuit_ResetProgressClears()
    {
        RunCarryOver.Save(Sample(1));
        string json = PlayerPrefs.GetString(GameSave.Key(RunCarryOver.SaveKeyName), "");
        StringAssert.Contains("120", json, "Phải nằm trong PlayerPrefs thì tắt game mới còn");

        GameSave.ClearAll();
        Assert.IsFalse(RunCarryOver.TryGet(1, out _), "Reset Progress xóa luôn đồ đã lưu");
    }

    [TestCase("")]
    [TestCase("hỏng{")]
    [TestCase("{}")]
    public void BrokenSave_IsTreatedAsEmpty(string json)
    {
        PlayerPrefs.SetString(GameSave.Key(RunCarryOver.SaveKeyName), json);
        Assert.IsFalse(RunCarryOver.TryGet(1, out _));
        RunCarryOver.Save(Sample(1));
        Assert.IsTrue(RunCarryOver.TryGet(1, out _), "Save hỏng thì lần lưu sau ghi lại được");
    }

    [Test]
    public void Snapshot_IsCopied_NotShared()
    {
        RunCarryOver.Snapshot s = Sample(1);
        RunCarryOver.Save(s);
        s.itemLevels[0] = 3;
        s.coins = 999;
        RunCarryOver.TryGet(1, out RunCarryOver.Snapshot got);
        Assert.AreEqual(1, got.itemLevels[0], "Mua thêm sau khi lưu không làm đổi bản chụp");
        Assert.AreEqual(120, got.coins);
    }
}
