using NUnit.Framework;

public class PlayerMovementTests
{
    [TestCase(0, 1, 1f, true)]
    [TestCase(1, 2, 1f, true)]
    [TestCase(2, 2, 1f, false)]
    [TestCase(0, 2, 0f, false)]
    [TestCase(0, 2, 0.05f, true)]
    public void CanJump(int jumpCount, int maxJumps, float timeScale, bool expected)
    {
        Assert.AreEqual(expected, PlayerMovement.CanJump(jumpCount, maxJumps, timeScale));
    }

    [TestCase(true, 0f, true)]
    [TestCase(true, -2f, true)]
    [TestCase(true, 15f, false)]
    [TestCase(false, 0f, false)]
    [TestCase(false, -5f, false)]
    public void ShouldResetJumps(bool isGrounded, float velocityY, bool expected)
    {
        Assert.AreEqual(expected, PlayerMovement.ShouldResetJumps(isGrounded, velocityY));
    }

    [TestCase(15f, 1, true)]
    [TestCase(-3f, 1, false)]
    [TestCase(15f, 2, false)]
    [TestCase(-3f, 2, false)]
    public void IsRisingPose(float velocityY, int jumpCount, bool expected)
    {
        Assert.AreEqual(expected, PlayerMovement.IsRisingPose(velocityY, jumpCount));
    }
}
