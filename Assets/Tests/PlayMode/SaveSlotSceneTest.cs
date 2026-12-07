using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SaveSlotSceneTest
{
    [SetUp]
    public void SetUp()
    {
        GameSave.DeleteAllSlots();
        ChapterRun.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameSave.DeleteAllSlots();
        ChapterRun.Clear();
        Time.timeScale = 1f;
    }

    private static MainMenuManager Menu => Object.FindAnyObjectByType<MainMenuManager>();

    private static Button Find(string name)
    {
        return Object.FindObjectsByType<Button>(FindObjectsInactive.Include).First(b => b.name == name);
    }

    private static IEnumerator LoadMenu()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
    }

    private static IEnumerator WaitForScene(string scene)
    {
        float timeout = Time.realtimeSinceStartup + 8f;
        while ((SceneFader.IsBusy || SceneManager.GetActiveScene().name != scene) && Time.realtimeSinceStartup < timeout)
            yield return null;
        yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator FirstTime_LoadDisabled_NewGameStartsChapter1InPickedSlot()
    {
        yield return LoadMenu();
        Assert.IsFalse(Find("LoadGameButton").IsInteractable(), "Chưa có dữ liệu thì CHƠI TIẾP mờ");

        Find("PlayButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.IsTrue(Menu.saveSlotPanel.activeInHierarchy);

        Find("SaveSlotCard2").onClick.Invoke();
        yield return WaitForScene("Intro");
        Assert.AreEqual(1, GameSave.Slot);
        Assert.AreEqual(0, ChapterRun.Selected);
        Assert.IsTrue(GameSave.HasData(1));

        IntroState.MarkSeen();
        yield return LoadMenu();
        Menu.LoadSlot(1);
        Menu.StartChapter(0);
        yield return WaitForScene("Game");
    }

    [UnityTest]
    public IEnumerator NewGame_OnUsedSlot_AsksBeforeErasing()
    {
        StarWallet.Add(100);
        yield return LoadMenu();
        Find("PlayButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);

        SaveSlotPanel panel = Menu.saveSlotPanel.GetComponent<SaveSlotPanel>();
        Find("SaveSlotCard1").onClick.Invoke();
        Assert.IsTrue(panel.IsConfirmOpen);
        Assert.AreEqual(100, StarWallet.Balance, "Chưa đồng ý thì chưa xóa");

        Menu.HandleEscape();
        Assert.IsFalse(panel.IsConfirmOpen, "Esc lần 1 chỉ đóng câu hỏi");
        Assert.IsTrue(Menu.saveSlotPanel.activeInHierarchy);
        Assert.AreEqual(100, StarWallet.Balance);

        Find("SaveSlotCard1").onClick.Invoke();
        Find("SaveSlotEraseButton").onClick.Invoke();
        Assert.AreEqual(0, StarWallet.Balance);
        yield return WaitForScene("Intro");
        Assert.AreEqual(0, ChapterRun.Selected);
    }

    [UnityTest]
    public IEnumerator LoadGame_PicksSlot_ThenOpensChapterSelect()
    {
        GameSave.StartNew(2);
        ChapterProgress.MarkCompleted(0);
        GameSave.SelectSlot(0);
        yield return LoadMenu();

        Assert.IsTrue(Find("LoadGameButton").IsInteractable());
        Find("LoadGameButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.IsFalse(Find("SaveSlotCard1").interactable, "Ô trống không chọn được");

        Find("SaveSlotCard3").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.AreEqual(2, GameSave.Slot);
        Assert.IsFalse(Menu.saveSlotPanel.activeSelf);
        Assert.IsTrue(Menu.chapterSelectPanel.activeInHierarchy);
        Assert.IsTrue(Find("ChapterCard2").interactable, "Đúng tiến độ của ô 3");
    }

    [UnityTest]
    public IEnumerator DeleteSlot_AsksFirst_ThenSlotIsBrandNewWithIntro()
    {
        StarWallet.Add(100);
        HighScore.ReportWave(12);
        IntroState.MarkSeen();
        yield return LoadMenu();
        Find("LoadGameButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);

        SaveSlotPanel panel = Menu.saveSlotPanel.GetComponent<SaveSlotPanel>();
        Assert.IsFalse(Find("SaveSlotDelete2").gameObject.activeSelf, "Ô trống không có nút XÓA");

        Find("SaveSlotDelete1").onClick.Invoke();
        Assert.IsTrue(panel.IsConfirmOpen);
        Find("SaveSlotCancelButton").onClick.Invoke();
        Assert.AreEqual(100, StarWallet.Balance, "Hủy thì giữ nguyên");

        Find("SaveSlotDelete1").onClick.Invoke();
        Find("SaveSlotEraseButton").onClick.Invoke();
        yield return null;
        Assert.IsFalse(GameSave.HasData(0));
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "Xóa không vào game");
        Assert.IsTrue(Menu.saveSlotPanel.activeInHierarchy);
        Assert.IsFalse(Find("SaveSlotDelete1").gameObject.activeSelf);
        Assert.IsFalse(Find("LoadGameButton").IsInteractable(), "Hết dữ liệu thì CHƠI TIẾP mờ");
        Assert.AreEqual("", Object.FindAnyObjectByType<BestWaveText>(FindObjectsInactive.Include).GetComponent<TMP_Text>().text, "Kỷ lục cũ phải biến mất khỏi menu");

        Menu.CloseSaveSlots();
        yield return new WaitForSecondsRealtime(0.3f);
        Find("PlayButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        Find("SaveSlotCard1").onClick.Invoke();
        Assert.IsFalse(panel.IsConfirmOpen, "Ô đã xóa là ô mới, không hỏi");
        yield return WaitForScene("Intro");
    }

    [UnityTest]
    public IEnumerator CodePanel_RewardsAndReportsWrongCode()
    {
        yield return LoadMenu();
        Menu.OpenSettings();
        Find("CodeButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);

        CheatCodePanel panel = Menu.codePanel.GetComponent<CheatCodePanel>();
        panel.Input.text = "abc";
        Find("CodeSubmitButton").onClick.Invoke();
        Assert.AreEqual(Loc.Get("code.wrong"), panel.Result);
        Assert.AreEqual(0, StarWallet.Balance);

        panel.Input.text = "hackgame";
        Find("CodeSubmitButton").onClick.Invoke();
        Assert.AreEqual(1000, StarWallet.Balance);
        Assert.AreEqual(Loc.Format("code.ok.stars", 1000), panel.Result);
        panel.Input.text = "hackgame";
        Find("CodeSubmitButton").onClick.Invoke();
        Assert.AreEqual(Loc.Get("code.used"), panel.Result, "Nhập lại mã cũ phải báo đã dùng");
        Assert.AreEqual(1000, StarWallet.Balance);
        Assert.IsTrue(Find("LoadGameButton").IsInteractable(), "Có dữ liệu thì CHƠI TIẾP sáng lại");

        Menu.HandleEscape();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(Menu.codePanel.activeSelf, "Esc đóng bảng mã trước");
        Assert.IsTrue(Menu.settingsPanel.activeSelf);
    }

    [UnityTest]
    public IEnumerator CoinCode_GivesCoinsAndOpensShop_OnNextChapterOnly()
    {
        RunCarryOver.AddBonusCoins(5000);
        ChapterRun.Select(0);
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSecondsRealtime(0.5f);

        Assert.AreEqual(5000, CoinManager.Instance.CurrentCoins);
        ShopManager shop = Object.FindAnyObjectByType<ShopManager>();
        Assert.IsTrue(shop.IsShopOpen, "Có xu thì mở Shop trước đợt 1");
        Assert.IsTrue(shop.shopPanel.activeInHierarchy, "Bảng Shop phải hiện thật, nếu không game đứng chờ mãi");
        Assert.AreEqual(0, RunCarryOver.TakeBonusCoins());

        Find("ContinueButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(4f);
        Assert.AreEqual(1f, Time.timeScale, 0.01f);
        Assert.AreEqual(1, Object.FindAnyObjectByType<WaveManager>().CurrentWave);
        Assert.IsNotNull(Object.FindAnyObjectByType<MeteorHealth>(), "Đóng Shop xong đợt 1 phải bắt đầu");
    }
}
