using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class IntroSceneTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");

    private bool hadIntroKey;
    private int savedIntro;
    private bool hadBestWave;
    private int savedBestWave;
    private int gameLoads;

    [SetUp]
    public void SetUp()
    {
        hadIntroKey = PlayerPrefs.HasKey(IntroState.Key);
        savedIntro = PlayerPrefs.GetInt(IntroState.Key, 0);
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);

        gameLoads = 0;
        SceneManager.sceneLoaded += CountGameLoads;
    }

    [TearDown]
    public void TearDown()
    {
        SceneManager.sceneLoaded -= CountGameLoads;

        Restore(IntroState.Key, hadIntroKey, savedIntro);
        Restore(BestWaveKey, hadBestWave, savedBestWave);
        PlayerPrefs.Save();

        Time.timeScale = 1f;
    }

    private static void Restore(string key, bool hadKey, int value)
    {
        if (hadKey)
            PlayerPrefs.SetInt(key, value);
        else
            PlayerPrefs.DeleteKey(key);
    }

    private void CountGameLoads(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Game")
        {
            gameLoads++;
        }
    }

    [UnityTest]
    public IEnumerator Skip_LoadsGameOnce_AndMarksSeen()
    {
        PlayerPrefs.DeleteKey(IntroState.Key);

        SceneManager.LoadScene("Intro");
        for (int i = 0; i < 3; i++)
        {
            yield return null;
        }

        IntroDirector director = Object.FindFirstObjectByType<IntroDirector>();
        Assert.IsNotNull(director, "Scene Intro thiếu IntroDirector");

        director.Skip();
        director.Skip();

        float deadline = Time.realtimeSinceStartup + 5f;
        while (SceneManager.GetActiveScene().name != "Game" &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.AreEqual("Game", SceneManager.GetActiveScene().name, "Bỏ qua intro phải vào scene Game");

        yield return new WaitForSecondsRealtime(1f);

        Assert.AreEqual(1, gameLoads, "Scene Game chỉ được load 1 lần");
        Assert.IsTrue(IntroState.HasSeen, "Bỏ qua cũng tính là đã xem intro");
    }

    [UnityTest]
    public IEnumerator Buttons_HaveKitFrame_KeepVietnameseFont()
    {
        SceneManager.LoadScene("Intro");
        yield return null;
        yield return null;

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Assert.AreEqual(1f, canvas.GetComponent<CanvasScaler>().matchWidthOrHeight, 0.001f, "Canvas Intro phải Match = 1");

        foreach (string name in new[] { "PrevButton", "NextButton" })
        {
            Transform button = canvas.transform.Find(name);
            Assert.IsNotNull(button.Find("Frame"), name + " thiếu khung kit");
            Assert.IsNotNull(button.GetComponent<UiButtonFeedback>(), name + " thiếu phản hồi");
            StringAssert.StartsWith("ChakraPetch", button.GetComponentInChildren<TMPro.TMP_Text>().font.name, name + ": Intro dùng Chakra Petch (có dấu tiếng Việt, 2026-11-20)");
        }
    }

    [UnityTest]
    public IEnumerator LockedPrevButton_LooksDimmed()
    {
        SceneManager.LoadScene("Intro");
        yield return null;
        yield return null;

        Transform prev = Object.FindFirstObjectByType<Canvas>().transform.Find("PrevButton");
        Assert.IsFalse(prev.GetComponent<Button>().IsInteractable());
        Assert.Less(prev.GetComponent<CanvasGroup>().alpha, 0.6f);
    }

    [UnityTest]
    public IEnumerator Captions_FollowLanguage()
    {
        try
        {
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                Loc.SetLanguage(language);
                SceneManager.LoadScene("Intro");
                yield return null;
                yield return null;

                TMPro.TMP_Text[] texts = Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude);
                foreach (string key in new[] { "intro.title", "intro.beat1", "intro.prev", "intro.next", "intro.hint" })
                {
                    string expected = Loc.Get(key);
                    TMPro.TMP_Text text = System.Array.Find(texts, t => t.text == expected);
                    Assert.IsNotNull(text, key + " (" + language + ") phải hiện \"" + expected + "\"");
                    Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 0.5f, key + " (" + language + ") cao hơn ô chữ");
                }
            }

            StringAssert.StartsWith("Trái Đất không còn an toàn", Loc.Resolve(Loc.Table, "intro.beat1", GameLanguage.Vietnamese), "Giữ lời kể đã chốt");
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }
}
