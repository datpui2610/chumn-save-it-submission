using NUnit.Framework;

public class ControlsTests
{
    [Test]
    public void MouseButtons_LeftSlash_RightShoot()
    {
        Assert.AreEqual(0, PlayerAttack.AttackMouseButton, "chém = chuột trái");
        Assert.AreEqual(1, PlayerGun.FireMouseButton, "bắn = chuột phải");
    }

    [Test]
    public void ShouldAttack()
    {
        Assert.IsTrue(PlayerAttack.ShouldAttack(true, 1f, false, true));
        Assert.IsFalse(PlayerAttack.ShouldAttack(true, 1f, true, true), "bấm lên nút UI (Pause...)");
        Assert.IsFalse(PlayerAttack.ShouldAttack(true, 0f, false, true), "Shop / Pause (timeScale 0)");
        Assert.IsFalse(PlayerAttack.ShouldAttack(false, 1f, false, true), "Game Over");
        Assert.IsFalse(PlayerAttack.ShouldAttack(true, 1f, false, false), "không bấm chuột");
    }
}
