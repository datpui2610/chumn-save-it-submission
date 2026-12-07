using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SceneFaderTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");

    private bool hadIntro;
    private int savedIntro;
    private bool hadBestWave;
    private int savedBestWave;
    private int gameLoads;

    [SetUp]
    public void SetUp()
    {
        hadIntro = PlayerPrefs.HasKey(IntroState.Key);
        savedIntro = PlayerPrefs.GetInt(IntroState.Key, 0);
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);

        PlayerPrefs.SetInt(IntroState.Key, 1);

        gameLoads = 0;
        SceneManager.sceneLoaded += CountGameLoads;
    }

    [TearDown]
    public void TearDown()
    {
        SceneManager.sceneLoaded -= CountGameLoads;

        Restore(IntroState.Key, hadIntro, savedIntro);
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
            gameLoads++;
    }

    private static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        yield return null;
        yield return null;
    }

    private static IEnumerator WaitForFader()
    {
        float timeout = Time.realtimeSinceStartup + 5f;
        while (SceneFader.IsBusy && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    [UnityTest]
    public IEnumerator PlayTwice_LoadsGameOnce()
    {
        yield return Load("MainMenu");
        MainMenuManager menu = Object.FindFirstObjectByType<MainMenuManager>();

        menu.StartChapter(0);
        menu.StartChapter(0);
        Assert.IsTrue(SceneFader.IsBusy);

        yield return WaitForFader();

        Assert.AreEqual(1, gameLoads, "Bấm đúp PLAY chỉ được load 1 lần");
        Assert.IsFalse(SceneFader.IsBusy);
        Assert.IsNull(Object.FindFirstObjectByType<SceneFader>(), "Fader phải tự hủy sau khi xong");
    }

    [UnityTest]
    public IEnumerator RestartTwice_FromGameOver_LoadsOnce_AndTimeRuns()
    {
        yield return Load("Game");
        gameLoads = 0;

        GameManager manager = Object.FindFirstObjectByType<GameManager>();
        manager.GameOver();
        Assert.AreEqual(0f, Time.timeScale);

        manager.RestartGame();
        manager.RestartGame();

        yield return WaitForFader();

        Assert.AreEqual(1, gameLoads, "Bấm đúp RESTART chỉ được load 1 lần");
        Assert.AreEqual(1f, Time.timeScale, "Vào lại game thời gian phải chạy");
    }

    [UnityTest]
    public IEnumerator Fader_BlocksClicks_WhileFading()
    {
        yield return Load("MainMenu");

        Object.FindFirstObjectByType<MainMenuManager>().StartChapter(0);
        yield return null;
        yield return null;

        var data = new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width / 2f, Screen.height / 2f) };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);

        Assert.IsNotEmpty(results);
        Assert.AreEqual("SceneFader", results[0].gameObject.name, "Màn đang tối mà vẫn bấm được nút phía dưới");

        yield return new WaitForSecondsRealtime(1.5f);
    }
}
