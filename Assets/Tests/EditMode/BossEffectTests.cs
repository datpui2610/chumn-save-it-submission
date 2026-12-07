using UnityEngine;
using System.Linq;
using NUnit.Framework;

public class BossEffectTests
{
    private const float Tolerance = 0.0001f;

    [Test]
    public void WarningScale_GrowsFrom08To12()
    {
        Assert.AreEqual(0.8f, WarningMarker.GetScale(0f, 1f), Tolerance);
        Assert.AreEqual(1.2f, WarningMarker.GetScale(1f, 1f), Tolerance);
    }

    [Test]
    public void WarningScale_BossIsBigger()
    {
        Assert.AreEqual(2.5f, MeteorSpawner.BossWarningScale, Tolerance);
        Assert.AreEqual(0.8f * 2.5f, WarningMarker.GetScale(0f, MeteorSpawner.BossWarningScale), Tolerance);
    }
    [Test]
    public void BossBurst_EightExplosions_SpreadOnBody()
    {
        Assert.AreEqual(8, MeteorHealth.BossBurstCount);
        Assert.AreEqual(Vector2.zero, MeteorHealth.GetBossBurstOffset(0, 8, 2f), "Vụ đầu ở tâm Boss");

        var offsets = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i < 8; i++)
        {
            Vector2 o = MeteorHealth.GetBossBurstOffset(i, 8, 2f);
            Assert.LessOrEqual(o.magnitude, 2f + Tolerance, "Nằm trong thân Boss");
            offsets.Add(o);
        }

        Assert.AreEqual(8, offsets.Distinct().Count(), "Không vụ nào trùng chỗ");
        Assert.Greater(offsets.Max(o => o.x) - offsets.Min(o => o.x), 2f, "Rải ngang thân Boss");
        Assert.Greater(offsets.Max(o => o.y) - offsets.Min(o => o.y), 2f, "Rải dọc thân Boss");
    }
}
