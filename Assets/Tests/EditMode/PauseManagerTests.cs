using NUnit.Framework;

public class PauseManagerTests
{
    [Test]
    public void FormatWave_UsesFixedCopy()
    {
        Assert.AreEqual(Loc.Format("pause.wave", 3), PauseManager.FormatWave(3));
    }
}
