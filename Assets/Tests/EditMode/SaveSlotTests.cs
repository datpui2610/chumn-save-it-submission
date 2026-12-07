using System.Linq;
using NUnit.Framework;

public class SaveSlotTests
{
    [SetUp]
    public void SetUp() { GameSave.DeleteAllSlots(); }

    [TearDown]
    public void TearDown() { GameSave.DeleteAllSlots(); }

    [Test]
    public void Slot1_KeepsOldKeyNames_OthersArePrefixed()
    {
        Assert.AreEqual("Test_StarBalance", GameSave.SlotKey(0, "StarBalance"));
        Assert.AreEqual("Test_Slot2_StarBalance", GameSave.SlotKey(1, "StarBalance"));
        Assert.AreEqual("Test_Slot3_StarBalance", GameSave.SlotKey(2, "StarBalance"));
    }

    [Test]
    public void Slots_DoNotShareProgress()
    {
        StarWallet.Add(100);
        ChapterProgress.MarkCompleted(0);
        HighScore.ReportWave(12);
        RunCarryOver.Save(new RunCarryOver.Snapshot { chapterIndex = 1, coins = 50 });

        GameSave.StartNew(1);
        Assert.AreEqual(0, StarWallet.Balance);
        Assert.IsFalse(ChapterProgress.IsUnlocked(1));
        Assert.AreEqual(0, HighScore.BestWave);
        Assert.IsFalse(RunCarryOver.TryGet(1, out _));

        StarWallet.Add(7);
        GameSave.SelectSlot(0);
        Assert.AreEqual(100, StarWallet.Balance);
        Assert.AreEqual(12, HighScore.BestWave);
        Assert.IsTrue(RunCarryOver.TryGet(1, out _));
    }

    [Test]
    public void StartNew_ErasesOnlyThatSlot()
    {
        StarWallet.Add(100);
        GameSave.StartNew(2);
        StarWallet.Add(40);
        HighScore.ReportWave(20);

        GameSave.StartNew(2);
        Assert.AreEqual(0, StarWallet.Balance);
        Assert.AreEqual(0, HighScore.BestWave);
        Assert.IsTrue(GameSave.HasData(2), "Ô vừa bắt đầu phải hiện trong CHƠI TIẾP");
        Assert.IsTrue(GameSave.HasData(0));
        Assert.IsFalse(GameSave.HasData(1));
    }

    [Test]
    public void HasAnyData_FalseWhenEmpty_TrueForOldSaveWithOnlyRecord()
    {
        Assert.IsFalse(GameSave.HasAnyData());
        HighScore.ReportWave(3);
        Assert.IsTrue(GameSave.HasAnyData());
    }

    [Test]
    public void Summary_ReadsSlotWithoutSelectingIt()
    {
        GameSave.StartNew(1);
        StarWallet.Add(30);
        ChapterProgress.MarkCompleted(0);
        HighScore.ReportWave(14);
        GameSave.SelectSlot(0);

        SaveSlotSummary summary = SaveSlotSummary.Load(1, 3);
        Assert.IsTrue(summary.hasData);
        Assert.AreEqual(2, summary.chapter);
        Assert.AreEqual(30, summary.stars);
        Assert.AreEqual(14, summary.bestWave);
        Assert.AreEqual(0, GameSave.Slot);
        Assert.AreEqual(3, SaveSlotSummary.GetChapter(0b111, 3));
    }

    [TestCase(SaveSlotMode.NewGame, false, true, false)]
    [TestCase(SaveSlotMode.NewGame, true, true, true)]
    [TestCase(SaveSlotMode.LoadGame, false, false, false)]
    [TestCase(SaveSlotMode.LoadGame, true, true, false)]
    public void PickRules(SaveSlotMode mode, bool hasData, bool canPick, bool confirm)
    {
        Assert.AreEqual(canPick, SaveSlotPanel.CanPick(mode, hasData));
        Assert.AreEqual(confirm, SaveSlotPanel.NeedsConfirm(mode, hasData));
    }

    [TestCase("hackgame", CheatReward.Stars)]
    [TestCase("  HackGame ", CheatReward.Stars)]
    [TestCase("mochuong", CheatReward.Chapters)]
    [TestCase("moskin", CheatReward.Skins)]
    [TestCase("mókin", CheatReward.Skins)]
    [TestCase("hackxu", CheatReward.Coins)]
    [TestCase("hãcku", CheatReward.Coins)]
    [TestCase("hack", CheatReward.None)]
    [TestCase("", CheatReward.None)]
    [TestCase(null, CheatReward.None)]
    public void Codes_FindReward(string typed, CheatReward expected)
    {
        Assert.AreEqual(expected, CheatCodes.Find(typed));
    }

    [Test]
    public void Codes_GiveRewardToCurrentSlot()
    {
        SkinSettings[] skins = SkinSettings.CreateDefaults();
        GameSave.StartNew(1);

        Assert.AreEqual(CheatReward.Stars, CheatCodes.Redeem("hackgame", 3, skins));
        Assert.AreEqual(CheatReward.AlreadyUsed, CheatCodes.Redeem("HACKGAME", 3, skins));
        Assert.AreEqual(1000, StarWallet.Balance, "Mỗi mã chỉ dùng 1 lần trong một ô");

        CheatCodes.Redeem("moskin", 3, skins);
        Assert.IsTrue(skins.All(SkinManager.Owns));
        Assert.AreEqual(1000, StarWallet.Balance, "Mở skin không trừ STAR");

        CheatCodes.Redeem("mochuong", 3, skins);
        Assert.IsTrue(ChapterProgress.IsUnlocked(2));

        CheatCodes.Redeem("hackxu", 3, skins);
        Assert.AreEqual(5000, RunCarryOver.TakeBonusCoins());
        Assert.AreEqual(0, RunCarryOver.TakeBonusCoins(), "Xu chỉ nhận một lần");
        Assert.AreEqual(CheatReward.AlreadyUsed, CheatCodes.Redeem("hackxu", 3, skins));
        Assert.AreEqual(0, RunCarryOver.TakeBonusCoins(), "Nhận xu rồi không nhập lại được");

        GameSave.SelectSlot(0);
        Assert.AreEqual(0, StarWallet.Balance, "Ô khác không được cộng");
        Assert.AreEqual(CheatReward.Stars, CheatCodes.Redeem("hackgame", 3, skins), "Ô khác có lượt nhập riêng");

        GameSave.StartNew(1);
        Assert.AreEqual(CheatReward.Stars, CheatCodes.Redeem("hackgame", 3, skins), "Chơi mới đè lên ô thì lượt nhập tính lại");
    }

    [Test]
    public void Intro_SeenOncePerSlot_NewGamePlaysItAgain()
    {
        IntroState.MarkSeen();
        Assert.IsTrue(IntroState.HasSeen);
        Assert.IsFalse(GameSave.HasData(0), "Chỉ xem intro chưa tính là có dữ liệu");

        GameSave.StartNew(1);
        Assert.IsFalse(IntroState.HasSeen, "Ô khác chưa xem");
        IntroState.MarkSeen();
        GameSave.SelectSlot(0);
        Assert.IsTrue(IntroState.HasSeen);

        GameSave.StartNew(1);
        Assert.IsFalse(IntroState.HasSeen, "Chơi mới đè lên ô thì chiếu lại");
    }

    [Test]
    public void UnlockAll_KeepsLastChapterCompleted()
    {
        ChapterProgress.MarkCompleted(2);
        ChapterProgress.UnlockAll(3);
        Assert.IsTrue(ChapterProgress.IsCompleted(2));
    }
}
