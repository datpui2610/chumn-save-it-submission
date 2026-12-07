using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MenuPanelPlayTest
{
    private int sceneLoads;

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        sceneLoads = 0;
        SceneManager.sceneLoaded += CountLoads;
    }

    [TearDown]
    public void TearDown()
    {
        SceneManager.sceneLoaded -= CountLoads;
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        Time.timeScale = 1f;
    }

    private void CountLoads(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Game" || scene.name == "Intro")
            sceneLoads++;
    }

    private static IEnumerator LoadMenu()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
    }

    private static Transform NewRoot(string name)
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        return go.transform;
    }

    private static TMP_Text NewText(Transform parent)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<TextMeshProUGUI>();
    }

    private static Button NewButton(Transform parent)
    {
        GameObject go = new GameObject("Card", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        return go.AddComponent<Button>();
    }

    private static ChapterSelectPanel BuildChapterPanel(MainMenuManager menu, out ChapterSelectPanel.ChapterCardView[] cards)
    {
        Transform root = NewRoot("TestChapterPanel");
        root.gameObject.SetActive(false);
        ChapterSettings[] settings = ChapterSettings.CreateDefaults();
        ChapterData[] chapters = settings.Select(ChapterData.Create).ToArray();

        cards = chapters.Select(_ => new ChapterSelectPanel.ChapterCardView
        {
            button = NewButton(root),
            titleText = NewText(root),
            statusText = NewText(root),
            lockIcon = new GameObject("Lock"),
            checkIcon = new GameObject("Check"),
        }).ToArray();

        ChapterSelectPanel panel = root.gameObject.AddComponent<ChapterSelectPanel>();
        panel.Configure(chapters, cards, NewText(root), menu);
        root.gameObject.SetActive(true);
        for (int i = 0; i < cards.Length; i++)
            Assert.AreEqual(Loc.Get("chapter." + settings[i].chapterNumber + ".title"), cards[i].titleText.text);
        return panel;
    }

    [UnityTest]
    public IEnumerator LockedChapterCard_DoesNothing_UnlockedCardSelectsChapter()
    {
        yield return LoadMenu();
        MainMenuManager menu = Object.FindAnyObjectByType<MainMenuManager>();
        BuildChapterPanel(menu, out ChapterSelectPanel.ChapterCardView[] cards);

        Assert.IsFalse(cards[1].button.interactable, "Chương 2 khóa khi chưa hoàn thành chương 1");
        StringAssert.Contains(Loc.Format("chapters.status.unlock", 1).Split(new[] { '\n' })[0], cards[1].statusText.text);
        Assert.IsTrue(cards[1].lockIcon.activeSelf);

        cards[1].button.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(-1, ChapterRun.Selected, "Bấm thẻ khóa không chọn chương");
        Assert.AreEqual(0, sceneLoads);

        ChapterProgress.MarkCompleted(0);
        menu.StartChapter(1);
        Assert.AreEqual(1, ChapterRun.Selected);

        float timeout = Time.realtimeSinceStartup + 5f;
        while (SceneFader.IsBusy && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.AreEqual(1, sceneLoads);
        Assert.AreEqual("Game", SceneManager.GetActiveScene().name, "Chương 2 vào thẳng Game (không Intro)");
    }

    [UnityTest]
    public IEnumerator SkinPanel_DoubleBuy_ChargesOnce()
    {
        yield return LoadMenu();
        Transform root = NewRoot("TestSkinPanel");
        root.gameObject.SetActive(false);
        SkinData[] skins = SkinSettings.CreateDefaults().Select(SkinData.Create).ToArray();
        SkinPanel.SkinCardView[] cards = Enumerable.Range(0, 4).Select(_ => new SkinPanel.SkinCardView
        {
            button = NewButton(root),
            preview = new GameObject("Preview", typeof(RectTransform), typeof(Image)).GetComponent<Image>(),
            nameText = NewText(root),
            priceText = NewText(root),
            equippedBadge = new GameObject("Badge"),
        }).ToArray();

        GameObject detailRoot = new GameObject("Detail", typeof(RectTransform));
        detailRoot.transform.SetParent(root, false);
        var detail = new SkinPanel.DetailView
        {
            root = detailRoot,
            nameText = NewText(detailRoot.transform),
            preview = new GameObject("DetailPreview", typeof(RectTransform), typeof(Image)).GetComponent<Image>(),
            perkText = NewText(detailRoot.transform),
            priceText = NewText(detailRoot.transform),
            actionButton = NewButton(detailRoot.transform),
            actionLabel = NewText(detailRoot.transform),
            closeButton = NewButton(detailRoot.transform),
        };
        detailRoot.SetActive(false);

        SkinPanel panel = root.gameObject.AddComponent<SkinPanel>();
        panel.Configure(skins, cards, NewButton(root), NewButton(root), NewText(root));
        panel.ConfigureDetail(detail);
        root.gameObject.SetActive(true);

        StarWallet.Add(100);
        panel.Refresh();
        Assert.AreEqual(Loc.Get("skins.equipped"), cards[0].priceText.text, "Skin mặc định đang trang bị");
        Assert.AreEqual("100", cards[1].priceText.text);

        cards[1].button.onClick.Invoke();
        Assert.IsTrue(panel.IsDetailOpen, "Bấm thẻ mở bảng thông tin");
        Assert.AreEqual(100, StarWallet.Balance, "Bấm thẻ chưa trừ STAR");
        Assert.AreEqual(Loc.Get("skin.chumn_ember.perk"), detail.perkText.text, "Bảng thông tin ghi công dụng");
        Assert.AreEqual(Loc.Get("skins.buy"), detail.actionLabel.text);

        detail.actionButton.onClick.Invoke();
        detail.actionButton.onClick.Invoke();

        Assert.AreEqual(0, StarWallet.Balance, "Mua đúng 100 STAR, bấm đúp không trừ thêm / không âm");
        Assert.AreEqual("chumn_ember", SkinManager.GetEquippedId(SkinTarget.Chumn), "Mua xong tự trang bị");
        Assert.AreEqual(Loc.Get("skins.equipped"), cards[1].priceText.text);
        Assert.IsFalse(panel.IsDetailOpen, "Mua xong tự về danh sách, không phải nhấn X");

        cards[0].button.onClick.Invoke();
        detail.actionButton.onClick.Invoke();
        Assert.AreEqual("chumn_default", SkinManager.GetEquippedId(SkinTarget.Chumn), "Chọn lại skin đã có");
        Assert.IsFalse(panel.IsDetailOpen, "Chọn xong tự về danh sách");

        cards[0].button.onClick.Invoke();
        Assert.AreEqual(Loc.Get("skins.equipped"), detail.actionLabel.text);
        Assert.IsFalse(detail.actionButton.interactable, "Đang dùng thì nút không bấm được");
        panel.OnDetailAction();
        Assert.IsTrue(panel.IsDetailOpen, "Không chọn được gì thì bảng thông tin vẫn mở");

        Assert.IsTrue(panel.CloseDetail(), "Esc / X đóng bảng thông tin");
        Assert.IsFalse(panel.IsDetailOpen);
        Assert.IsFalse(panel.CloseDetail(), "Đóng rồi thì không còn gì để đóng");

        panel.ShowTarget(SkinTarget.Ship);
        Assert.AreEqual(Loc.Get("skin.ship_default.name"), cards[0].nameText.text, "Tên skin theo ngôn ngữ đang chọn");
        Assert.AreEqual(Loc.Get("skins.equipped"), cards[0].priceText.text, "Tab SHIP có skin mặc định riêng");

        Assert.IsTrue(cards[1].button.interactable);
        cards[1].button.onClick.Invoke();
        Assert.IsTrue(panel.IsDetailOpen);
        Assert.AreEqual(Loc.Format("skins.need", 100), detail.actionLabel.text);
        Assert.IsFalse(detail.actionButton.interactable);
        CanvasGroup actionGroup = detail.actionButton.GetComponent<CanvasGroup>();
        Assert.IsNotNull(actionGroup, "Nút hành động mờ đi khi không bấm được");
        Assert.Less(actionGroup.alpha, 0.7f, "Thiếu STAR: nút mờ, không trông như bấm được");
        detail.actionButton.onClick.Invoke();
        Assert.AreEqual("ship_default", SkinManager.GetEquipped(SkinTarget.Ship, skins.Select(s => s.Settings).ToArray()).skinId);
    }
}
