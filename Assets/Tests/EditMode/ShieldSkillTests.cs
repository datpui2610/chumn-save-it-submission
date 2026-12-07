using NUnit.Framework;
using UnityEngine;

public class ShieldSkillTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(1, 3f)]
    [TestCase(2, 4f)]
    [TestCase(3, 5f)]
    public void Duration_PerLevel(int level, float expected)
    {
        Assert.AreEqual(expected, ShieldSkill.GetDuration(level), Tolerance);
    }

    [TestCase(1, 25f)]
    [TestCase(2, 21f)]
    [TestCase(3, 17f)]
    public void Cooldown_PerLevel(int level, float expected)
    {
        Assert.AreEqual(expected, ShieldSkill.GetCooldown(level), Tolerance);
    }

    [TestCase(1, false, 0f, 1f, true)]
    [TestCase(0, false, 0f, 1f, false)]
    [TestCase(1, true, 0f, 1f, false)]
    [TestCase(1, false, 3f, 1f, false)]
    [TestCase(1, false, 0f, 0f, false)]
    public void CanActivate(int level, bool isActive, float cooldownRemaining, float timeScale, bool expected)
    {
        Assert.AreEqual(expected, ShieldSkill.CanActivate(level, isActive, cooldownRemaining, timeScale));
    }
}
