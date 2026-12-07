using NUnit.Framework;
using UnityEngine;

public class PlayerFeelTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(1f, 6f, -6f)]
    [TestCase(-1f, 6f, 6f)]
    [TestCase(0f, 6f, 0f)]
    public void LeanAngle_FollowsMoveDirection(float moveInput, float maxLean, float expected)
    {
        Assert.AreEqual(expected, PlayerFeel.GetLeanAngle(moveInput, maxLean), Tolerance);
    }

    [TestCase(false, -360f)]
    [TestCase(true, 360f)]
    public void FlipAngle_MakesOneFullTurn(bool facingLeft, float fullTurn)
    {
        Assert.AreEqual(0f, PlayerFeel.GetFlipAngle(0f, facingLeft), Tolerance);
        Assert.AreEqual(fullTurn, PlayerFeel.GetFlipAngle(1f, facingLeft), Tolerance);
    }

    [Test]
    public void FlipAngle_FastAtStart_ThenSlowsDown_AndClamps()
    {
        float half = Mathf.Abs(PlayerFeel.GetFlipAngle(0.5f, false));

        Assert.Greater(half, 180f, "Nửa thời gian đầu phải quay được hơn nửa vòng");
        Assert.AreEqual(-360f, PlayerFeel.GetFlipAngle(2f, false), Tolerance, "Quá giờ vẫn là đúng 1 vòng");
    }

    [TestCase(0.8f, 1f, -0.2f)]
    [TestCase(1f, 1f, 0f)]
    [TestCase(1.25f, 1f, 0.25f)]
    public void FeetCompensation_KeepsFeetOnGround(float scaleY, float halfHeight, float expected)
    {
        Assert.AreEqual(expected, PlayerFeel.GetFeetCompensation(scaleY, halfHeight), Tolerance);
    }

    [Test]
    public void SquashScale_StartsAtPeak_EndsAtNormal()
    {
        Vector2 peak = new Vector2(1.25f, 0.8f);

        Vector2 start = PlayerFeel.GetSquashScale(peak, 0f);
        Vector2 end = PlayerFeel.GetSquashScale(peak, 1f);
        Vector2 middle = PlayerFeel.GetSquashScale(peak, 0.5f);

        Assert.AreEqual(1.25f, start.x, Tolerance, "Đầu hiệu ứng: đúng độ bẹt");
        Assert.AreEqual(0.8f, start.y, Tolerance, "Đầu hiệu ứng: đúng độ bẹt");
        Assert.AreEqual(1f, end.x, Tolerance, "Hết hiệu ứng: về bình thường");
        Assert.AreEqual(1f, end.y, Tolerance, "Hết hiệu ứng: về bình thường");
        Assert.That(middle.x, Is.InRange(1f, 1.25f), "Giữa hiệu ứng: đang trở về");
    }
}
