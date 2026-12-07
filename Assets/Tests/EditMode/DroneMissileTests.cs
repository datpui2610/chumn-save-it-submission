using NUnit.Framework;
using UnityEngine;

public class DroneMissileTests
{
    private const float Tolerance = 0.001f;

    [TestCase(1, 1.5f)]
    [TestCase(2, 1.2f)]
    [TestCase(3, 0.9f)]
    public void Drone_FireInterval(int level, float expected)
    {
        Assert.AreEqual(expected, DroneSkill.GetFireInterval(level), Tolerance);
    }

    [Test]
    public void Drone_Damage_IsOne()
    {
        Assert.AreEqual(1, DroneSkill.Damage);
    }

    [TestCase(1, 0f, 1f, true, true)]
    [TestCase(0, 0f, 1f, true, false)]
    [TestCase(1, 0.5f, 1f, true, false)]
    [TestCase(1, 0f, 0f, true, false)]
    [TestCase(1, 0f, 1f, false, false)]
    public void Drone_ShouldFire(int level, float timer, float timeScale, bool hasTarget, bool expected)
    {
        Assert.AreEqual(expected, DroneSkill.ShouldFire(level, timer, timeScale, hasTarget));
    }

    [Test]
    public void Drone_AimsStraight_AtStillTarget()
    {
        Vector2 aim = DroneSkill.GetAimDirection(Vector2.zero, new Vector2(0f, 10f), Vector2.zero, 25f);

        Assert.AreEqual(0f, aim.x, Tolerance);
        Assert.AreEqual(1f, aim.y, Tolerance);
    }

    [Test]
    public void Drone_AimsAhead_OfFallingMeteor()
    {
        Vector2 aim = DroneSkill.GetAimDirection(Vector2.zero, new Vector2(10f, 0f), new Vector2(0f, -5f), 25f);
        Vector2 expected = new Vector2(10f, -2f).normalized;

        Assert.AreEqual(expected.x, aim.x, Tolerance);
        Assert.AreEqual(expected.y, aim.y, Tolerance);
    }

    [TestCase(1, 6f)]
    [TestCase(2, 5f)]
    [TestCase(3, 4f)]
    public void Missile_LaunchInterval(int level, float expected)
    {
        Assert.AreEqual(expected, MissileSkill.GetLaunchInterval(level), Tolerance);
    }

    [Test]
    public void Missile_Damage_IsThree()
    {
        Assert.AreEqual(3, HomingMissile.Damage);
    }

    [TestCase(1, 0f, 1f, true, true)]
    [TestCase(0, 0f, 1f, true, false)]
    [TestCase(1, 0.5f, 1f, true, false)]
    [TestCase(1, 0f, 0f, true, false)]
    [TestCase(1, 0f, 1f, false, false)]
    public void Missile_ShouldLaunch(int level, float timer, float timeScale, bool hasTarget, bool expected)
    {
        Assert.AreEqual(expected, MissileSkill.ShouldLaunch(level, timer, timeScale, hasTarget));
    }

    [Test]
    public void Missile_Turn_LimitedByMaxDegrees()
    {
        Vector2 turned = HomingMissile.TurnTowards(Vector2.up, Vector2.right, 45f);
        float half = Mathf.Sqrt(0.5f);

        Assert.AreEqual(half, turned.x, Tolerance, "Quay về bên phải, tối đa 45 độ");
        Assert.AreEqual(half, turned.y, Tolerance);
    }

    [Test]
    public void Missile_Turn_SmallAngle_PointsExactlyAtTarget()
    {
        Vector2 toTarget = new Vector2(0.1f, 1f);
        Vector2 turned = HomingMissile.TurnTowards(Vector2.up, toTarget, 45f);

        Assert.AreEqual(toTarget.normalized.x, turned.x, Tolerance);
        Assert.AreEqual(toTarget.normalized.y, turned.y, Tolerance);
    }

    [Test]
    public void Missile_Turn_TargetBehind_StillTurns()
    {
        Vector2 turned = HomingMissile.TurnTowards(Vector2.up, Vector2.down, 90f);

        Assert.AreEqual(1f, turned.magnitude, Tolerance);
        Assert.AreEqual(0f, turned.y, Tolerance, "Quay đúng 90 độ");
    }

    [TestCase(3.9f, false)]
    [TestCase(4f, true)]
    public void Missile_ExpiresAfterFourSeconds(float age, bool expected)
    {
        Assert.AreEqual(expected, HomingMissile.IsExpired(age));
    }
}
