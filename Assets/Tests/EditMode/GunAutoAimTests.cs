using NUnit.Framework;
using UnityEngine;

public class GunAutoAimTests
{
    [Test]
    public void LeadPoint_AheadOfFallingMeteor()
    {
        Vector2 lead = GunAim.GetLeadPoint(Vector2.zero, new Vector2(10f, 0f), new Vector2(0f, -5f), 10f);
        Assert.AreEqual(10f, lead.x, 0.001f);
        Assert.AreEqual(-5f, lead.y, 0.001f, "Bay 10 đơn vị mất 1 giây → nhắm chỗ thiên thạch sẽ tới sau 1 giây");
    }

    [Test]
    public void LeadPoint_StillTarget_IsTarget()
    {
        Vector2 lead = GunAim.GetLeadPoint(new Vector2(1f, 1f), new Vector2(4f, 5f), Vector2.zero, 25f);
        Assert.AreEqual(new Vector2(4f, 5f), lead);
    }

    [TestCase(2.9f, true)]
    [TestCase(3.4f, true)]
    [TestCase(3.6f, false)]
    public void PointerOnTarget_RadiusPlusMargin(float distance, bool expected)
    {
        Assert.AreEqual(expected, AutoTarget.IsUnderPointer(new Vector2(1f, 2f), 3f, new Vector2(1f + distance, 2f)));
    }

    [Test]
    public void LeadPoint_ZeroSpeed_NoDivideByZero()
    {
        Vector2 lead = GunAim.GetLeadPoint(Vector2.zero, new Vector2(3f, 3f), new Vector2(0f, -2f), 0f);
        Assert.AreEqual(new Vector2(3f, 3f), lead);
    }
}
