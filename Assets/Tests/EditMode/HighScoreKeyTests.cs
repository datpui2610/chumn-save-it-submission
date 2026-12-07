using NUnit.Framework;
using UnityEngine;

public class HighScoreKeyTests
{
    private const string RealKey = "BestWave";
    private bool hadReal;
    private int realValue;

    [SetUp]
    public void SetUp()
    {
        hadReal = PlayerPrefs.HasKey(RealKey);
        realValue = PlayerPrefs.GetInt(RealKey, 0);
        PlayerPrefs.DeleteKey(GameSave.Key("BestWave"));
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(GameSave.Key("BestWave"));
        if (hadReal) PlayerPrefs.SetInt(RealKey, realValue);
        else PlayerPrefs.DeleteKey(RealKey);
        PlayerPrefs.Save();
    }

    [Test]
    public void ReportWave_InTests_WritesPrefixedKey_NotRealRecord()
    {
        Assert.AreEqual("Test_", GameSave.Prefix, "SaveIsolationEditMode phải đặt tiền tố test");

        HighScore.ReportWave(realValue + 50);

        Assert.AreEqual(realValue + 50, PlayerPrefs.GetInt("Test_BestWave", 0), "Kỷ lục trong test ghi vào khóa có tiền tố");
        Assert.AreEqual(realValue + 50, HighScore.BestWave);
        Assert.AreEqual(hadReal, PlayerPrefs.HasKey(RealKey), "Không tạo / xóa kỷ lục thật");
        Assert.AreEqual(realValue, PlayerPrefs.GetInt(RealKey, 0), "Kỷ lục thật giữ nguyên");
    }

    [Test]
    public void RealPlayer_KeyStaysBestWave()
    {
        string saved = GameSave.Prefix;
        try
        {
            GameSave.Prefix = "";
            Assert.AreEqual(RealKey, GameSave.Key("BestWave"), "Người chơi thật vẫn đọc kỷ lục cũ, không mất dữ liệu");
        }
        finally
        {
            GameSave.Prefix = saved;
        }
    }
}
