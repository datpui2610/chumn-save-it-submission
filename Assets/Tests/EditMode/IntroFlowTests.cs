using NUnit.Framework;
using UnityEngine;

public class IntroFlowTests
{
    private bool hadKey;
    private int savedValue;

    [SetUp]
    public void SetUp()
    {
        hadKey = PlayerPrefs.HasKey(IntroState.Key);
        savedValue = PlayerPrefs.GetInt(IntroState.Key, 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadKey)
            PlayerPrefs.SetInt(IntroState.Key, savedValue);
        else
            PlayerPrefs.DeleteKey(IntroState.Key);

        PlayerPrefs.Save();
    }

    [TestCase(false, true, "Intro")]
    [TestCase(true, true, "Game")]
    [TestCase(false, false, "Game")]
    public void PlayScene_DependsOnIntroState(bool seen, bool available, string expected)
    {
        Assert.AreEqual(expected, MainMenuManager.GetPlaySceneName(seen, available));
    }

    [Test]
    public void MarkSeen_MakesHasSeenTrue()
    {
        PlayerPrefs.DeleteKey(IntroState.Key);
        Assert.IsFalse(IntroState.HasSeen, "Chưa xem thì HasSeen phải false");

        IntroState.MarkSeen();

        Assert.IsTrue(IntroState.HasSeen, "Sau MarkSeen thì HasSeen phải true");
    }

    [Test]
    public void ResetSeen_MakesHasSeenFalse()
    {
        IntroState.MarkSeen();
        Assert.IsTrue(IntroState.HasSeen, "Sau MarkSeen thì HasSeen phải true");

        IntroState.ResetSeen();

        Assert.IsFalse(IntroState.HasSeen, "Sau ResetSeen thì HasSeen phải false");
    }
}
