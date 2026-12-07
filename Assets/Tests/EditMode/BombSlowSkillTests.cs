using NUnit.Framework;
using UnityEngine;

public class BombSlowSkillTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(1, 40f)]
    [TestCase(2, 35f)]
    [TestCase(3, 30f)]
    public void Bomb_Cooldown(int level, float expected)
    {
        Assert.AreEqual(expected, BombSkill.GetCooldown(level), Tolerance);
    }

    [TestCase(1, 5)]
    [TestCase(2, 8)]
    [TestCase(3, 12)]
    public void Bomb_BossDamage(int level, int expected)
    {
        Assert.AreEqual(expected, BombSkill.GetBossDamage(level));
    }

    [TestCase(1, 0f, 1f, true)]
    [TestCase(0, 0f, 1f, false)]
    [TestCase(1, 0.5f, 1f, false)]
    [TestCase(1, 0f, 0f, false)]
    [TestCase(1, 0f, 0.05f, true)]
    public void Bomb_CanActivate(int level, float cooldown, float timeScale, bool expected)
    {
        Assert.AreEqual(expected, BombSkill.CanActivate(level, cooldown, timeScale));
    }

    [TestCase(0f, 0f, 0f, true)]
    [TestCase(0f, 17f, 0f, true)]
    [TestCase(0f, 18f, 0f, false)]
    [TestCase(0f, 18f, 2f, true)]
    [TestCase(31f, 0f, 0f, false)]
    [TestCase(-31f, 0f, 2f, true)]
    public void Bomb_IsOnScreen(float x, float y, float radius, bool expected)
    {
        var halfSize = new Vector2(30f, 17f);
        Assert.AreEqual(expected, BombSkill.IsOnScreen(new Vector2(x, y), radius, Vector2.zero, halfSize));
    }

    [TestCase(1, 3f, 30f)]
    [TestCase(2, 4f, 26f)]
    [TestCase(3, 5f, 22f)]
    public void Slow_DurationAndCooldown(int level, float duration, float cooldown)
    {
        Assert.AreEqual(duration, SlowTimeSkill.GetDuration(level), Tolerance);
        Assert.AreEqual(cooldown, SlowTimeSkill.GetCooldown(level), Tolerance);
    }

    [Test]
    public void Slow_HalvesMeteorSpeed()
    {
        Assert.AreEqual(0.5f, SlowTimeSkill.SlowFactor, Tolerance);
    }

    [TestCase(1, false, 0f, 1f, true)]
    [TestCase(0, false, 0f, 1f, false)]
    [TestCase(1, true, 0f, 1f, false)]
    [TestCase(1, false, 3f, 1f, false)]
    [TestCase(1, false, 0f, 0f, false)]
    public void Slow_CanActivate(int level, bool isActive, float cooldown, float timeScale, bool expected)
    {
        Assert.AreEqual(expected, SlowTimeSkill.CanActivate(level, isActive, cooldown, timeScale));
    }

    [TestCase(16f / 9f)]
    [TestCase(21f / 9f)]
    [TestCase(4f / 3f)]
    public void Overlay_CoversView_EvenWhileShaking(float aspect)
    {
        const float size = 17f;
        const float shake = 0.6f;

        Vector2 cover = ScreenOverlay.GetCoverSize(size, aspect);

        Assert.GreaterOrEqual(cover.y, 2f * (size + shake));
        Assert.GreaterOrEqual(cover.x, 2f * (size * aspect + shake));
    }

    [Test]
    public void SfxThrottle_SameClipSameFrame_PlaysOnce()
    {
        AudioClip a = AudioClip.Create("a", 100, 1, 44100, false);
        AudioClip b = AudioClip.Create("b", 100, 1, 44100, false);
        var throttle = new SfxThrottle();

        Assert.IsTrue(throttle.ShouldPlay(a, 5));
        Assert.IsFalse(throttle.ShouldPlay(a, 5), "Cùng âm, cùng frame");
        Assert.IsTrue(throttle.ShouldPlay(b, 5), "Âm khác vẫn kêu");
        Assert.IsTrue(throttle.ShouldPlay(a, 6), "Frame sau kêu lại được");

        Object.DestroyImmediate(a);
        Object.DestroyImmediate(b);
    }
}
