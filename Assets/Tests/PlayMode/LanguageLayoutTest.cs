using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public abstract class LanguageLayoutTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");

    protected abstract GameLanguage language { get; }
    private readonly List<string> problems = new List<string>();
    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        Loc.SetLanguage(language);
        problems.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        PlayerPrefs.Save();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator MainMenu_AllScreensFit()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        var menu = Object.FindAnyObjectByType<MainMenuManager>();
        Check("MainMenu");

        foreach (SaveSlotMode mode in new[] { SaveSlotMode.NewGame, SaveSlotMode.LoadGame })
        {
            GameSave.StartNew(1);
            HighScore.ReportWave(30);
            StarWallet.Add(99999);
            if (mode == SaveSlotMode.NewGame) menu.OpenNewGame(); else menu.OpenLoadGame();
            yield return Wait();
            Check("SaveSlots " + mode);
            SaveSlotPanel slots = menu.saveSlotPanel.GetComponent<SaveSlotPanel>();
            System.Array.Find(slots.GetComponentsInChildren<Button>(true), b => b.name == "SaveSlotDelete2").onClick.Invoke();
            yield return null;
            Check("SaveSlots delete " + mode);
            slots.CloseConfirm();
            menu.CloseSaveSlots();
            yield return Wait();
        }
        GameSave.DeleteAllSlots();

        menu.PlayGame();
        yield return Wait();
        Check("ChapterSelect");
        menu.CloseChapterSelect();
        yield return Wait();

        menu.OpenSkins();
        yield return Wait();
        Check("Shop skin / CHUMN");
        Object.FindAnyObjectByType<SkinPanel>().ShowTarget(SkinTarget.Ship);
        yield return Wait();
        Check("Shop skin / SHIP");
        menu.CloseSkins();
        yield return Wait();

        menu.OpenHowToPlay();
        yield return Wait();
        Check("HowToPlay");
        menu.CloseHowToPlay();
        yield return Wait();

        menu.OpenSettings();
        yield return Wait();
        Check("Settings");

        menu.OpenCodes();
        yield return Wait();
        Check("Codes");

        Report();
    }

    [UnityTest]
    public IEnumerator Game_AllScreensFit()
    {
        SceneManager.LoadScene("Game");
        yield return new WaitForSecondsRealtime(0.5f);
        Check("HUD");

        var shop = Object.FindAnyObjectByType<ShopManager>();
        shop.OpenShop();
        yield return Wait();
        var tabs = Object.FindAnyObjectByType<ShopTabs>(FindObjectsInactive.Include);
        for (int tab = 0; tab < 3; tab++)
        {
            tabs.Show(tab);
            yield return Wait();
            Check("Shop tab " + tab);
        }

        shop.CloseShop();
        yield return Wait();

        var pause = Object.FindAnyObjectByType<PauseManager>();
        pause.Pause();
        yield return Wait();
        Check("Pause");
        pause.OpenSettings();
        yield return Wait();
        Check("Settings (Pause)");
        pause.HandleEscape();
        yield return Wait();
        pause.Resume();
        yield return Wait();

        var complete = Object.FindAnyObjectByType<ChapterCompleteScreen>(FindObjectsInactive.Include);
        complete.Show(Loc.Format("complete.title", 1), ChapterCompleteScreen.FormatReward(100), 0);
        yield return new WaitForSecondsRealtime(1.3f);
        Check("Chapter complete");
        UiPanelTransition.Hide(FindPanel("ChapterCompletePanel"));
        yield return Wait();

        var victory = Object.FindAnyObjectByType<VictoryScreen>(FindObjectsInactive.Include);
        victory.Show(Loc.Get("victory.title"), Loc.Get("victory.subtitle"));
        yield return new WaitForSecondsRealtime(1.3f);
        Check("Victory");
        UiPanelTransition.Hide(FindPanel("VictoryPanel"));
        yield return Wait();

        Object.FindAnyObjectByType<GameManager>().GameOver();
        yield return new WaitForSecondsRealtime(1.5f);
        Check("Game Over");

        Report();
    }

    [UnityTest]
    public IEnumerator Intro_AllBeatsFit()
    {
        SceneManager.LoadScene("Intro");
        yield return null;
        Button next = System.Array.Find(Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude), b => b.name == "NextButton");
        Assert.IsNotNull(next, "Intro thiếu NextButton");

        for (int beat = 1; beat <= 5; beat++)
        {
            next.onClick.Invoke();
            yield return Wait();
            Check("Intro khung " + beat);
            if (beat < 5)
            {
                next.onClick.Invoke();
                yield return Wait();
            }
        }

        Report();
    }

    private static IEnumerator Wait()
    {
        yield return new WaitForSecondsRealtime(0.35f);
    }

    private static GameObject FindPanel(string name)
    {
        foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
        {
            if (rt.name == name)
                return rt.gameObject;
        }

        return null;
    }

    private void Check(string where)
    {
        LocTable table = Loc.Table;
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
        {
            if (!text.isActiveAndEnabled || string.IsNullOrWhiteSpace(text.text) || IsHidden(text.transform))
                continue;

            text.ForceMeshUpdate();
            string name = where + " / " + PathOf(text.transform) + " \"" + text.text.Replace("\n", "\\n") + "\"";

            if (text.isTextOverflowing)
                problems.Add("tràn ô: " + name);

            if ((text.overflowMode == TextOverflowModes.Ellipsis || text.overflowMode == TextOverflowModes.Truncate)
                && text.textInfo.characterCount < text.GetParsedText().Length)
                problems.Add("bị cắt: " + name);

            if (text.font == null || !text.font.name.StartsWith("ChakraPetch"))
                problems.Add("sai phông (" + (text.font != null ? text.font.name : "null") + "): " + name);

            if (language == GameLanguage.Vietnamese && LocTextScan.IsUntranslatedEnglish(table, text.text))
                problems.Add("còn tiếng Anh: " + name);
        }
    }

    private void Report()
    {
        var unique = new List<string>(new HashSet<string>(problems));
        unique.Sort();
        Assert.IsEmpty(unique, language + ":\n" + string.Join("\n", unique));
    }

    private static bool IsHidden(Transform t)
    {
        foreach (CanvasGroup group in t.GetComponentsInParent<CanvasGroup>())
        {
            if (group.alpha < 0.01f)
                return true;
        }

        return false;
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null && p.parent != null; p = p.parent)
            path = p.name + "/" + path;
        return path;
    }
}

public class LanguageLayoutVietnameseTest : LanguageLayoutTest
{
    protected override GameLanguage language => GameLanguage.Vietnamese;
}

public class LanguageLayoutEnglishTest : LanguageLayoutTest
{
    protected override GameLanguage language => GameLanguage.English;
}
