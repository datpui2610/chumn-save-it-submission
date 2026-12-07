using System.Linq;
using NUnit.Framework;

public class DropMathTests
{
    [TestCase(0, 0f)]
    [TestCase(1, 0.04f)]
    [TestCase(2, 0.07f)]
    [TestCase(3, 0.10f)]
    [TestCase(5, 0.10f)]
    public void GetDropChance_ByLuckyLevel(int level, float expected)
    {
        Assert.AreEqual(expected, ItemDropper.GetDropChance(level), 0.0001f);
    }

    [Test]
    public void CanDrop_AtMostThreeItems()
    {
        Assert.IsTrue(ItemDropper.CanDrop(2));
        Assert.IsFalse(ItemDropper.CanDrop(3));
        Assert.AreEqual(3, ItemDropper.MaxItems);
    }

    [Test]
    public void PickType_HalfAndHalf()
    {
        Assert.AreEqual(PickupType.DoubleCoin, ItemDropper.PickType(0f));
        Assert.AreEqual(PickupType.DoubleCoin, ItemDropper.PickType(0.49f));
        Assert.AreEqual(PickupType.Repair, ItemDropper.PickType(0.5f));
        Assert.AreEqual(PickupType.Repair, ItemDropper.PickType(0.99f));
    }

    [Test]
    public void ClampX_InsideShipRange()
    {
        Assert.AreEqual(14f, ItemDropper.ClampX(25f));
        Assert.AreEqual(-14f, ItemDropper.ClampX(-20f));
        Assert.AreEqual(3f, ItemDropper.ClampX(3f));
    }

    [Test]
    public void Blink_OnlyInLastTwoSeconds()
    {
        Assert.IsTrue(PickupItem.GetBlinkVisible(0f));
        Assert.IsTrue(PickupItem.GetBlinkVisible(3.9f));

        bool[] lastTwo = Enumerable.Range(0, 40).Select(i => PickupItem.GetBlinkVisible(4f + i * 0.05f)).ToArray();
        Assert.IsTrue(lastTwo.Contains(true) && lastTwo.Contains(false), "2 giây cuối nhấp nháy (cả hiện lẫn ẩn)");
        Assert.AreEqual(6f, PickupItem.LifeTime);
        Assert.AreEqual(2f, PickupItem.BlinkTime);
    }

    [Test]
    public void Overlaps2D_IgnoresDepth()
    {
        var player = new UnityEngine.Bounds(new UnityEngine.Vector3(0f, -8.75f, 5f), new UnityEngine.Vector3(2f, 2f, 0f));
        var item = new UnityEngine.Bounds(new UnityEngine.Vector3(0.5f, -8.8f, 0f), new UnityEngine.Vector3(1.2f, 1.2f, 0f));
        var far = new UnityEngine.Bounds(new UnityEngine.Vector3(5f, -8.8f, 0f), new UnityEngine.Vector3(1.2f, 1.2f, 0f));

        Assert.IsFalse(player.Intersects(item), "Bounds.Intersects so cả z → không dùng được");
        Assert.IsTrue(PickupItem.Overlaps2D(player, item));
        Assert.IsFalse(PickupItem.Overlaps2D(player, far));
    }

    [Test]
    public void RepairAmount_IsTen()
    {
        Assert.AreEqual(10, ItemDropper.RepairAmount);
    }

    [Test]
    public void PickupSound_NotEmpty_InRange()
    {
        float[] samples = SfxSynth.CreatePickup();
        Assert.Greater(samples.Length, 0);
        Assert.IsTrue(samples.All(s => s >= -1f && s <= 1f));
    }
}
