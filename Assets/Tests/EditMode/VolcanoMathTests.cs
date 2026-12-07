using NUnit.Framework;

public class VolcanoMathTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void EruptionCount_RisesThenHolds()
    {
        Assert.AreEqual(1, VolcanoEruptions.GetEruptionCount(21, 21, 30, 1, 3));
        Assert.AreEqual(2, VolcanoEruptions.GetEruptionCount(25, 21, 30, 1, 3));
        Assert.AreEqual(3, VolcanoEruptions.GetEruptionCount(30, 21, 30, 1, 3));
        Assert.AreEqual(3, VolcanoEruptions.GetEruptionCount(35, 21, 30, 1, 3), "Quá Wave cuối giữ 3");
    }

    [Test]
    public void EruptionTime_EvenlySpaced()
    {
        Assert.AreEqual(3f, VolcanoEruptions.GetEruptionTime(1, 2, 9f), Tolerance);
        Assert.AreEqual(6f, VolcanoEruptions.GetEruptionTime(2, 2, 9f), Tolerance);
        Assert.AreEqual(0f, VolcanoEruptions.GetEruptionTime(1, 0, 9f), Tolerance);
    }

    [Test]
    public void StoneLandingX_SpreadAndClamped()
    {
        Assert.AreEqual(-3f, VolcanoEruptions.GetStoneLandingX(0f, 0, 4, 3f, -14f, 14f), Tolerance);
        Assert.AreEqual(3f, VolcanoEruptions.GetStoneLandingX(0f, 3, 4, 3f, -14f, 14f), Tolerance);
        Assert.AreEqual(14f, VolcanoEruptions.GetStoneLandingX(14f, 3, 4, 3f, -14f, 14f), Tolerance);
        Assert.AreEqual(-14f, VolcanoEruptions.GetStoneLandingX(-14f, 0, 4, 3f, -14f, 14f), Tolerance);
        Assert.AreEqual(5f, VolcanoEruptions.GetStoneLandingX(5f, 0, 1, 3f, -14f, 14f), Tolerance);

        foreach (float center in new[] { -14f, 14f })
        {
            for (int i = 0; i < 4; i++)
            {
                float x = VolcanoEruptions.GetStoneLandingX(center, i, 4, 3f, -14f, 14f);
                Assert.That(x, Is.InRange(-14f, 14f));
            }
        }
    }

    [Test]
    public void BossEruptionsDue()
    {
        Assert.AreEqual(0, VolcanoEruptions.GetBossEruptionsDue(100, 100, 0));
        Assert.AreEqual(1, VolcanoEruptions.GetBossEruptionsDue(60, 100, 0));
        Assert.AreEqual(2, VolcanoEruptions.GetBossEruptionsDue(30, 100, 0));
        Assert.AreEqual(1, VolcanoEruptions.GetBossEruptionsDue(30, 100, 1));
        Assert.AreEqual(2, VolcanoEruptions.GetBossEruptionsDue(0, 100, 0), "Chết một phát → phun nốt cả 2 đợt");
        Assert.AreEqual(0, VolcanoEruptions.GetBossEruptionsDue(0, 100, 2), "Không bao giờ quá 2 đợt");
        Assert.AreEqual(1, VolcanoEruptions.GetBossEruptionsDue(0, 100, 1));
    }

    [Test]
    public void ExtraStones()
    {
        ChapterSettings[] chapters = ChapterSettings.CreateDefaults();
        ChapterSettings landing = chapters[2];

        Assert.AreEqual(4, VolcanoEruptions.GetExtraStones(landing, 21, false));
        Assert.AreEqual(2 * 4 + 8, VolcanoEruptions.GetExtraStones(landing, 25, true));
        Assert.AreEqual(3 * 4 + 8, VolcanoEruptions.GetExtraStones(landing, 30, true));
        Assert.AreEqual(0, VolcanoEruptions.GetExtraStones(chapters[0], 5, true), "Chương 1 không có núi lửa");
        Assert.AreEqual(0, VolcanoEruptions.GetExtraStones(chapters[1], 15, true), "Chương 2 không có núi lửa");
        Assert.AreEqual(0, VolcanoEruptions.GetExtraStones(null, 21, false));
    }
}
