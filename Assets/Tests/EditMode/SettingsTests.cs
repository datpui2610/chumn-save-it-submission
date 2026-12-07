using NUnit.Framework;
using UnityEngine;

public class SettingsTests
{
    private bool hadKey;
    private int savedValue;

    [SetUp]
    public void SetUp()
    {
        hadKey = PlayerPrefs.HasKey(GameSettings.CameraShakeKey);
        savedValue = PlayerPrefs.GetInt(GameSettings.CameraShakeKey, 1);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadKey)
            PlayerPrefs.SetInt(GameSettings.CameraShakeKey, savedValue);
        else
            PlayerPrefs.DeleteKey(GameSettings.CameraShakeKey);

        PlayerPrefs.Save();
    }

    [Test]
    public void CameraShake_OnByDefault()
    {
        PlayerPrefs.DeleteKey(GameSettings.CameraShakeKey);
        Assert.IsTrue(GameSettings.CameraShakeEnabled);
    }

    [Test]
    public void CameraShake_SavesChoice()
    {
        GameSettings.CameraShakeEnabled = false;

        Assert.IsFalse(GameSettings.CameraShakeEnabled);
        Assert.AreEqual(0, PlayerPrefs.GetInt(GameSettings.CameraShakeKey, -1));
    }

    [TestCase(0.5f, 0f, 1f, "50%")]
    [TestCase(1f, 0f, 1f, "100%")]
    [TestCase(0f, 0f, 1f, "0%")]
    [TestCase(0.5f, 0.0001f, 1f, "50%")]
    public void FormatPercent_ByRange(float value, float min, float max, string expected)
    {
        Assert.AreEqual(expected, SettingsMenu.FormatPercent(value, min, max));
    }
}
