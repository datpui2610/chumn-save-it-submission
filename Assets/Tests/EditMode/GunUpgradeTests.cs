using NUnit.Framework;

public class GunUpgradeTests
{
    [TestCase(0, 400)]
    [TestCase(1, 900)]
    [TestCase(2, 1400)]
    [TestCase(3, 2500)]
    public void Cost_PerLevel(int currentLevel, int expected)
    {
        Assert.AreEqual(expected, UpgradeManager.GetGunCost(currentLevel, 400));
    }

    [TestCase(0, 0)]
    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(3, 2)]
    [TestCase(4, 3)]
    public void Damage_PerLevel(int level, int expected)
    {
        Assert.AreEqual(expected, UpgradeManager.GetGunDamage(level));
    }

    [TestCase(1, 1)]
    [TestCase(2, 1)]
    [TestCase(3, 1)]
    public void BulletCount_AlwaysOne(int level, int expected)
    {
        Assert.AreEqual(expected, UpgradeManager.GetGunBulletCount(level));
    }

    [TestCase(1, 2.5f)]
    [TestCase(2, 2.5f)]
    [TestCase(3, 3.5f)]
    [TestCase(4, 7f)]
    public void FireRate_PerLevel(int level, float expected)
    {
        Assert.AreEqual(expected, UpgradeManager.GetGunFireRate(level), 0.0001f);
    }

    [TestCase(1, 25f)]
    [TestCase(2, 35f)]
    [TestCase(3, 35f)]
    [TestCase(4, 45f)]
    public void BulletSpeed_RifleFaster(int level, float expected)
    {
        Assert.AreEqual(expected, UpgradeManager.GetGunBulletSpeed(level), 0.0001f);
    }

    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    [TestCase(4, false)]
    public void Rifle_Level2And3(int level, bool expected)
    {
        Assert.AreEqual(expected, UpgradeManager.IsRifle(level));
    }

    [Test]
    public void MaxLevel_Is4_MachineGun()
    {
        Assert.AreEqual(4, UpgradeManager.MaxGunLevel);
        Assert.IsTrue(UpgradeManager.IsMachineGun(4));
        Assert.IsFalse(UpgradeManager.IsMachineGun(3));
    }

    [Test]
    public void MachineGunArt_GripAndMuzzleSolid()
    {
        UnityEngine.Color32[] px = GunArt.PaintMachineGun();
        int At(UnityEngine.Vector2Int c) => px[(GunArt.MachineGunHeight - 1 - c.y) * GunArt.MachineGunWidth + c.x].a;
        Assert.AreEqual(255, At(GunArt.MachineGunGripCell));
        Assert.AreEqual(255, At(GunArt.MachineGunMuzzleCell));
    }
}
