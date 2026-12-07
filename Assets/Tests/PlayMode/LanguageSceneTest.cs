using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class LanguageSceneTest
{
    private const string KeysHint = " — chạy Tools > Chumn Language > Apply Text Keys rồi thử lại";

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator NoEnglishLeft_WhenVietnamese([Values("MainMenu", "Game", "Intro")] string scene)
    {
        Loc.SetLanguage(GameLanguage.Vietnamese);
        SceneManager.LoadScene(scene);
        yield return null;
        yield return null;

        LocTable table = Loc.Table;
        var codeDriven = LocTextScan.FindCodeDrivenTexts(Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include));

        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            LocalizedText localized = text.GetComponent<LocalizedText>();
            if (localized != null)
            {
                Assert.IsTrue(table.Keys.Contains(localized.Key), scene + "/" + text.name + ": mã không có trong bảng: " + localized.Key);
                if (text.gameObject.activeInHierarchy)
                    Assert.AreEqual(Loc.Get(localized.Key), text.text, scene + "/" + text.name + ": chữ chưa theo ngôn ngữ");
                continue;
            }

            if (codeDriven.Contains(text))
                continue;

            Assert.IsFalse(LocTextScan.IsUntranslatedEnglish(table, text.text), scene + "/" + text.name + ": còn chữ tiếng Anh \"" + text.text + "\"" + KeysHint);
        }
    }

    [UnityTest]
    public IEnumerator HudAndPause_SwitchLanguageWhilePaused_UpdatesAndResumes()
    {
        Loc.SetLanguage(GameLanguage.Vietnamese);
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        WaveManager waves = Object.FindAnyObjectByType<WaveManager>();
        PauseManager pause = Object.FindAnyObjectByType<PauseManager>();
        pause.Pause();
        yield return null;

        TMP_Text waveLine = pause.GetComponentsInChildren<TMP_Text>(true).Concat(Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            .First(t => t.text == Loc.Format("pause.wave", waves.CurrentWave));
        TMP_Text[] locked = Object.FindObjectsByType<SkillSlotUI>(FindObjectsInactive.Include)
            .SelectMany(s => s.GetComponentsInChildren<TMP_Text>(true)).Where(t => t.name.Contains("Locked")).ToArray();
        Assert.IsNotEmpty(locked, "Thiếu chữ LOCKED dưới ô kỹ năng");
        foreach (TMP_Text text in locked)
            Assert.AreEqual(Loc.Get("hud.locked"), text.text, "Ô kỹ năng chưa mua: chữ theo tiếng Việt");

        Loc.SetLanguage(GameLanguage.English);
        yield return null;

        Assert.AreEqual("WAVE " + waves.CurrentWave + " •", waveLine.text, "Đang Pause đổi ngôn ngữ → dòng WAVE đổi ngay");
        foreach (TMP_Text text in locked)
            Assert.AreEqual("LOCKED", text.text);

        pause.Resume();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(1f, Time.timeScale, "Resume → game chạy tiếp");

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        MeteorHealth meteor = null;
        float waited = 0f;
        while (meteor == null && waited < 10f)
        {
            meteor = Object.FindAnyObjectByType<MeteorHealth>();
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.IsNotNull(meteor, "Đợt không chạy tiếp sau khi đổi ngôn ngữ");
        int before = spawner.CurrentMeteorCount;
        meteor.TakeDamage(9999);
        yield return null;
        Assert.Less(spawner.CurrentMeteorCount, before, "Phá thiên thạch → bộ đếm đợt giảm");
    }

    [UnityTest]
    public IEnumerator SwitchLanguage_WhileBannerAndChapterCardShow_UpdatesShownText()
    {
        Loc.SetLanguage(GameLanguage.Vietnamese);
        SceneManager.LoadScene("Game");
        yield return new WaitForSeconds(0.6f);

        WaveAnnouncementUI banner = Object.FindAnyObjectByType<WaveAnnouncementUI>();
        WaveUI hud = Object.FindAnyObjectByType<WaveUI>();
        hud.meteorText.text = "sentinel";
        Loc.SetLanguage(GameLanguage.English);
        Assert.AreEqual(Loc.Format("wave.title", 1), banner.announcementText.text, "Chữ WAVE đang hiện đổi sang tiếng Anh ngay");
        Assert.AreEqual(Loc.Format("hud.wave", 1), hud.waveText.text, "Chữ WAVE trên HUD đổi ngay");
        Assert.AreEqual("sentinel", hud.meteorText.text, "Đổi ngôn ngữ không ghi lại bộ đếm meteor");

        ChapterCard card = Object.FindAnyObjectByType<ChapterCard>(FindObjectsInactive.Include);
        ChapterSettings chapter2 = ChapterSettings.CreateDefaults()[1];
        card.StartCoroutine(card.Play(chapter2));
        yield return null;
        TMP_Text title = card.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "TitleText");
        Assert.AreEqual(Loc.GetOr("chapter.2.title", chapter2.title), title.text);
        Loc.SetLanguage(GameLanguage.Vietnamese);
        Assert.AreEqual(Loc.GetOr("chapter.2.title", chapter2.title), title.text, "Thẻ chương đang chạy đổi sang tiếng Việt ngay");
        Assert.AreNotEqual(Loc.Resolve(Loc.Table, "chapter.2.title", GameLanguage.English), title.text);
    }
}
