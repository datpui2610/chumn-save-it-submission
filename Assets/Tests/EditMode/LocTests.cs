using NUnit.Framework;
using UnityEngine;

public class LocTests
{
    private const string Header = "key\ten\tvi\n";

    [TearDown]
    public void ForgetLanguage()
    {
        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
    }

    [Test]
    public void Parse_ReadsKeyEnglishVietnamese_SkipsCommentsAndHeader()
    {
        LocTable table = LocTable.Parse(Header + "# ghi chú\n\nmenu.play\tPLAY\tCHƠI\n");

        Assert.IsTrue(table.TryGet("menu.play", GameLanguage.Vietnamese, out string vi));
        Assert.AreEqual("CHƠI", vi);
        Assert.IsTrue(table.TryGet("menu.play", GameLanguage.English, out string en));
        Assert.AreEqual("PLAY", en);
        Assert.AreEqual(1, table.Keys.Count);
        CollectionAssert.IsEmpty(table.Problems);
    }

    [Test]
    public void Parse_EscapedNewline_BecomesLineBreak()
    {
        LocTable table = LocTable.Parse(Header + "intro.beat1\tA\\nB\tC\\nD\n");

        table.TryGet("intro.beat1", GameLanguage.English, out string en);
        table.TryGet("intro.beat1", GameLanguage.Vietnamese, out string vi);
        Assert.AreEqual("A\nB", en);
        Assert.AreEqual("C\nD", vi);
    }

    [Test]
    public void Parse_ReportsDuplicateEmptyAndPlaceholderMismatch()
    {
        LocTable table = LocTable.Parse(Header +
            "menu.play\tPLAY\tCHƠI\n" +
            "menu.play\tPLAY\tCHƠI\n" +
            "menu.quit\tQUIT\t\n" +
            "wave.title\tWAVE {0}\tĐỢT\n");

        Assert.AreEqual(3, table.Problems.Count, string.Join(" | ", table.Problems));
        Assert.IsFalse(table.TryGet("menu.quit", GameLanguage.Vietnamese, out _), "Ô rỗng coi như thiếu");
    }

    [Test]
    public void GetPlaceholders_SortedDistinct()
    {
        CollectionAssert.AreEqual(new[] { 0, 1 }, LocTable.GetPlaceholders("{1} và {0} rồi {1}"));
        CollectionAssert.IsEmpty(LocTable.GetPlaceholders("không có chỗ thay"));
    }

    [Test]
    public void Resolve_FallsBackToEnglishThenKey()
    {
        LocTable table = LocTable.Parse(Header + "menu.play\tPLAY\tCHƠI\nmenu.quit\tQUIT\t\n");

        Assert.AreEqual("CHƠI", Loc.Resolve(table, "menu.play", GameLanguage.Vietnamese));
        Assert.AreEqual("QUIT", Loc.Resolve(table, "menu.quit", GameLanguage.Vietnamese), "Thiếu bản Việt → bản Anh");
        Assert.AreEqual("menu.unknown", Loc.Resolve(table, "menu.unknown", GameLanguage.English), "Thiếu mã → chính mã");
    }

    [Test]
    public void GetOr_UsesTableWhenKeyExists_ElseFallback()
    {
        Assert.IsTrue(Loc.Table.Has("settings.language"));
        Assert.IsFalse(Loc.Table.Has("chapter.99.title"));
        Assert.AreEqual(Loc.Get("settings.language"), Loc.GetOr("settings.language", "fallback"));
        Assert.AreEqual("ASTEROID X", Loc.GetOr("chapter.99.title", "ASTEROID X"));
    }

    [Test]
    public void Current_DefaultsToVietnamese_SetLanguagePersistsAndRaisesOnce()
    {
        string realKey = Loc.LanguageKeyName;
        bool hadReal = PlayerPrefs.HasKey(realKey);
        int realValue = PlayerPrefs.GetInt(realKey, -1);

        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        Assert.AreEqual(GameLanguage.Vietnamese, Loc.Current, "Lần đầu = tiếng Việt");

        int raised = 0;
        System.Action onChanged = () => raised++;
        Loc.Changed += onChanged;
        try
        {
            Loc.SetLanguage(GameLanguage.English);
            Loc.SetLanguage(GameLanguage.English);
        }
        finally
        {
            Loc.Changed -= onChanged;
        }

        Assert.AreEqual(1, raised, "Chỉ báo khi thật sự đổi");
        Assert.AreEqual(GameLanguage.English, Loc.Current);
        Assert.AreEqual((int)GameLanguage.English, PlayerPrefs.GetInt(GameSave.Key(Loc.LanguageKeyName), -1));
        Assert.AreEqual(hadReal, PlayerPrefs.HasKey(realKey), "Test không được đụng lựa chọn thật");
        Assert.AreEqual(realValue, PlayerPrefs.GetInt(realKey, -1));
    }
}
