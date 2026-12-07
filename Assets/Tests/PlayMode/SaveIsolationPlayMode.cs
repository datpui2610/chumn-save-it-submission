using NUnit.Framework;
using UnityEngine;

[SetUpFixture]
public class SaveIsolationPlayMode
{
    [OneTimeSetUp]
    public void UseTestKeys()
    {
        GameSave.Prefix = "Test_";
        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        DisplaySettings.DeleteSaved();
        GameSave.DeleteAllSlots();
    }

    [OneTimeTearDown]
    public void RestoreRealKeys()
    {
        GameSave.DeleteAllSlots();
        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        DisplaySettings.DeleteSaved();
        GameSave.Prefix = "";
    }
}
