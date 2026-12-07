using NUnit.Framework;

public class GunMagazineTests
{
    [TestCase(0, 30)]
    [TestCase(1, 30)]
    [TestCase(3, 30)]
    [TestCase(4, 60)]
    public void Capacity_MachineGun60(int gunLevel, int expected)
    {
        Assert.AreEqual(expected, GunMagazine.GetCapacity(gunLevel));
    }

    [Test]
    public void BiggerCapacity_RefillsAtOnce_ReloadAndRefillUseIt()
    {
        GunMagazine magazine = Empty();
        magazine.SetCapacity(60);
        Assert.IsFalse(magazine.IsReloading);
        Assert.AreEqual(60, magazine.Rounds);

        for (int i = 0; i < 60; i++)
            Assert.IsTrue(magazine.TryUse());
        magazine.SetCapacity(60);
        Assert.IsTrue(magazine.IsReloading, "Cùng cỡ băng thì không tự đầy");
        magazine.Tick(GunMagazine.ReloadTime);
        Assert.AreEqual(60, magazine.Rounds);

        magazine.TryUse();
        magazine.Refill();
        Assert.AreEqual(60, magazine.Rounds);
    }

    private static GunMagazine Empty()
    {
        var magazine = new GunMagazine();
        for (int i = 0; i < 30; i++)
            Assert.IsTrue(magazine.TryUse(), "Viên " + (i + 1));
        return magazine;
    }

    [Test]
    public void ThirtyShots_ThenReloadsThreeSeconds()
    {
        GunMagazine magazine = Empty();
        Assert.AreEqual(0, magazine.Rounds);
        Assert.IsTrue(magazine.IsReloading, "Hết băng → tự nạp");
        Assert.IsFalse(magazine.TryUse(), "Đang nạp không bắn được");

        magazine.Tick(2.9f);
        Assert.IsTrue(magazine.IsReloading);
        Assert.IsFalse(magazine.TryUse());

        magazine.Tick(0.2f);
        Assert.IsFalse(magazine.IsReloading);
        Assert.AreEqual(30, magazine.Rounds, "Dự trữ vô cực: luôn nạp đủ băng");
        Assert.IsTrue(magazine.TryUse());
    }

    [Test]
    public void Refill_CancelsReload()
    {
        GunMagazine magazine = Empty();
        magazine.Refill();
        Assert.IsFalse(magazine.IsReloading);
        Assert.AreEqual(30, magazine.Rounds);
    }

    [Test]
    public void Progress_And_Text()
    {
        GunMagazine magazine = Empty();
        Assert.AreEqual(0f, magazine.ReloadProgress, 0.001f);
        magazine.Tick(1.5f);
        Assert.AreEqual(0.5f, magazine.ReloadProgress, 0.001f);
        Assert.AreEqual("27 / ∞", AmmoUI.Format(27));
        Assert.AreEqual(Loc.Format("hud.reload", 2), AmmoUI.FormatReload(1.5f));
    }
}
