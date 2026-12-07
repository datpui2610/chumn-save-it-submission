using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class UiConsistencyTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";

    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        Time.timeScale = 1f;
    }

    private static string PathOf(Transform t)
    {
        return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    }

    private static void AssertNoDefaultSprite()
    {
        foreach (Image image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!image.enabled || image.sprite == null || image.name.EndsWith("Fill") || image.name.EndsWith("Trail"))
                continue;

            Assert.AreNotEqual("UISprite", image.sprite.name, PathOf(image.transform) + " còn dùng khung mặc định của Unity" + SetupHint);
            Assert.AreNotEqual("Background", image.sprite.name, PathOf(image.transform) + " còn dùng khung mặc định của Unity" + SetupHint);
        }
    }

    private static void AssertUiFont()
    {
        if (!File.Exists("Assets/Fonts/ChakraPetch-Bold SDF.asset"))
            Assert.Ignore("Chưa có font Chakra Petch (bỏ qua kiểm tra font)");

        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            StringAssert.StartsWith("ChakraPetch", text.font.name, PathOf(text.transform) + " chưa dùng font Chakra Petch" + SetupHint);
    }

    [UnityTest]
    public IEnumerator Game_NoDefaultSprite_AllTextsUseUiFont()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        AssertNoDefaultSprite();
        AssertUiFont();
    }

    [UnityTest]
    public IEnumerator MainMenu_NoDefaultSprite_AllTextsUseUiFont()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;

        AssertNoDefaultSprite();
        AssertUiFont();
    }
}
