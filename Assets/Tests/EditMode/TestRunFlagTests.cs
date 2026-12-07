using NUnit.Framework;
using UnityEngine;

public class TestRunFlagTests
{
    [TearDown]
    public void TearDown()
    {
        ChapterRun.Clear();
    }

    [Test]
    public void MarkTestRun_StopsRecordAndRewards()
    {
        var host = new GameObject("TestWaveManager");
        try
        {
            WaveManager waves = host.AddComponent<WaveManager>();
            ChapterRun.Select(0);
            Assert.IsTrue(waves.CountsForRecord, "Chơi chương chọn từ menu → tính kỷ lục");

            waves.MarkTestRun();
            Assert.IsTrue(waves.IsTestRun);
            Assert.IsFalse(waves.CountsForRecord, "Đã nhảy đợt bằng cửa sổ thử nghiệm → không tính");
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }
}
