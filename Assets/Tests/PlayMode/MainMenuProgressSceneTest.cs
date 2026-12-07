using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MainMenuProgressSceneTest
{
    private const string SetupHint = " — chạy Tools > Chumn Chapter > Setup Menu Panels";
    private const string ShopArtPath = "Assets/Art/UI/btn_shop.png";

    private int gameLoads;

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        gameLoads = 0;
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
        if (scene.name == "Game")
            gameLoads++;
    }

    private static IEnumerator LoadMenu()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
    }

    private static MainMenuManager Menu => Object.FindAnyObjectByType<MainMenuManager>();

    private static Button Find(string name)
    {
        return Object.FindAnyObjectByType<Canvas>().GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);
    }

    [UnityTest]
    public IEnumerator ChapterSelect_Chapter2LockedUntilChapter1Done()
    {
        yield return LoadMenu();
        Assert.IsNotNull(Menu.chapterSelectPanel, "MainMenuManager chưa gán chapterSelectPanel" + SetupHint);

        Menu.PlayGame();
        yield return new WaitForSecondsRealtime(0.4f);

        Assert.IsTrue(Menu.chapterSelectPanel.activeInHierarchy, "mở bảng chọn chương");
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "chưa đổi scene");

        Button chapter1 = Find("ChapterCard1");
        Button chapter2 = Find("ChapterCard2");
        Assert.IsTrue(chapter1.interactable);
        Assert.IsFalse(chapter2.interactable, "Chương 2 khóa khi chưa hoàn thành chương 1");

        ChapterProgress.MarkCompleted(0);
        Menu.chapterSelectPanel.GetComponent<ChapterSelectPanel>().Refresh();
        Assert.IsTrue(chapter2.interactable, "Hoàn thành chương 1 → mở chương 2");

        Button chapter3 = Find("ChapterCard3");
        Assert.IsNotNull(chapter3, "Thiếu thẻ chương 3" + SetupHint);
        Assert.IsFalse(chapter3.interactable, "Chương 3 khóa tới khi xong chương 2");
        ChapterProgress.MarkCompleted(1);
        Menu.chapterSelectPanel.GetComponent<ChapterSelectPanel>().Refresh();
        Assert.IsTrue(chapter3.interactable, "Hoàn thành chương 2 → mở chương 3");

        chapter2.onClick.Invoke();
        float timeout = Time.realtimeSinceStartup + 5f;
        while (SceneFader.IsBusy && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.AreEqual(1, ChapterRun.Selected);
        Assert.AreEqual("Game", SceneManager.GetActiveScene().name);
        Assert.AreEqual(1, gameLoads);
    }

    [UnityTest]
    public IEnumerator SkinButton_OpensSkinPanel_EscClosesLayers()
    {
        yield return LoadMenu();
        Assert.IsNotNull(Menu.skinPanel, "MainMenuManager chưa gán skinPanel" + SetupHint);
        Assert.IsNotNull(Find("SkinButton"), "Thiếu nút SKIN" + SetupHint);

        Find("SkinButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.IsTrue(Menu.skinPanel.activeInHierarchy, "Nút SKIN mở bảng SKIN");

        Image starIcon = Menu.skinPanel.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name == "StarIcon");
        Assert.IsNotNull(starIcon, "Thiếu icon ngôi sao ở số dư" + SetupHint);
        Assert.IsNotNull(starIcon.sprite);
        StringAssert.Contains("star_icon", starIcon.sprite.name);

        SkinPanel skins = Menu.skinPanel.GetComponent<SkinPanel>();

        Image chumnTab = Find("ChumnTab").GetComponent<Image>();
        Image shipTab = Find("ShipTab").GetComponent<Image>();
        Sprite active = chumnTab.sprite;
        Assert.AreNotEqual(active, shipTab.sprite, "Mở SHOP: tab CHUMN sáng, TÀU tối");
        skins.ShowTarget(SkinTarget.Ship);
        Assert.AreEqual(active, shipTab.sprite, "Chuyển sang TÀU → tab TÀU sáng");
        Assert.AreNotEqual(active, chumnTab.sprite, "… và tab CHUMN tối");
        skins.ShowTarget(SkinTarget.Chumn);
        Assert.AreEqual(active, chumnTab.sprite);
        Button secondCard = Menu.skinPanel.GetComponentsInChildren<Button>(false).First(b => b.name == "SkinCard2");
        secondCard.onClick.Invoke();
        yield return null;
        Assert.IsTrue(skins.IsDetailOpen, "Bấm thẻ mở bảng thông tin" + SetupHint);
        Assert.IsNotNull(Find("SkinActionButton"), "Thiếu nút MUA trong bảng thông tin" + SetupHint);

        Menu.HandleEscape();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(skins.IsDetailOpen, "Esc lần 1 đóng bảng thông tin");
        Assert.IsTrue(Menu.skinPanel.activeInHierarchy, "SHOP vẫn mở");

        Menu.HandleEscape();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(Menu.skinPanel.activeInHierarchy, "Esc đóng bảng SKIN");

        Menu.PlayGame();
        yield return new WaitForSecondsRealtime(0.4f);
        Menu.HandleEscape();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(Menu.chapterSelectPanel.activeInHierarchy, "Esc đóng bảng chọn chương");
    }

    [UnityTest]
    public IEnumerator BestWave_StaysBelowPanels()
    {
        yield return LoadMenu();
        Transform canvas = Object.FindAnyObjectByType<Canvas>().transform;
        BestWaveText best = canvas.GetComponentInChildren<BestWaveText>(true);
        Assert.IsNotNull(best);

        foreach (GameObject panel in new[] { Menu.chapterSelectPanel, Menu.skinPanel })
        {
            Assert.IsNotNull(panel, "Thiếu bảng" + SetupHint);
            Assert.Less(best.transform.GetSiblingIndex(), panel.transform.GetSiblingIndex(), "BEST WAVE phải nằm dưới " + panel.name);
        }
    }

    [UnityTest]
    public IEnumerator Panels_TextsFitBoxes_AndHaveAllGlyphs()
    {
        yield return LoadMenu();
        StarWallet.Add(100);

        foreach (GameObject panel in new[] { Menu.chapterSelectPanel, Menu.skinPanel })
        {
            Assert.IsNotNull(panel, "Thiếu bảng" + SetupHint);
            panel.SetActive(true);
            yield return null;

            foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(false))
            {
                text.ForceMeshUpdate();
                Rect box = text.rectTransform.rect;
                Assert.LessOrEqual(text.preferredHeight, box.height + 0.5f, panel.name + "/" + text.name + " cao hơn ô chứa" + SetupHint);
                Assert.LessOrEqual(text.preferredWidth, box.width + 0.5f, panel.name + "/" + text.name + " (" + text.text + ") rộng hơn ô chứa" + SetupHint);

                foreach (char c in text.text)
                    Assert.IsTrue(text.font.HasCharacter(c, true, true), text.name + " thiếu ký tự '" + c + "'");
            }

            panel.SetActive(false);
        }
    }

    [UnityTest]
    public IEnumerator LockedCards_LockedLabelDoesNotOverlapOtherTexts()
    {
        yield return LoadMenu();
        Assert.IsNotNull(Menu.chapterSelectPanel, "Thiếu bảng chọn chương" + SetupHint);
        Menu.chapterSelectPanel.SetActive(true);
        Menu.chapterSelectPanel.GetComponent<ChapterSelectPanel>().Refresh();
        yield return null;

        foreach (string cardName in new[] { "ChapterCard2", "ChapterCard3" })
        {
            Button card = Find(cardName);
            Assert.IsNotNull(card, "Thiếu " + cardName + SetupHint);
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>(false);
            TMP_Text locked = texts.FirstOrDefault(t => t.name == "LockedLabel");
            Assert.IsNotNull(locked, cardName + " khóa mà không hiện LOCKED" + SetupHint);

            foreach (TMP_Text other in texts.Where(t => t != locked))
            {
                Assert.IsFalse(WorldRect(locked.rectTransform).Overlaps(WorldRect(other.rectTransform)),
                    cardName + ": LOCKED chồng lên " + other.name + " (" + other.text + ")" + SetupHint);
            }
        }
    }

    private static Rect WorldRect(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    [UnityTest]
    public IEnumerator MenuButtons_TextOnly_OneLocalizedLabelCenteredInFrame()
    {
        const string LabelsHint = " — chạy Tools > Chumn Language > Menu Button Labels";
        try
        {
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                Loc.SetLanguage(language);
                yield return LoadMenu();

                Rect area = MenuButtonLayout.GetSharedLabelArea();

                foreach (string name in MenuButtonLayout.Buttons)
                {
                    Button button = Find(name);
                    Assert.IsNotNull(button, "Thiếu " + name + SetupHint);
                    bool isPlay = name == "PlayButton";
                    float scale = isPlay ? MenuButtonLayout.PlayScale : 1f;

                    Image image = button.GetComponent<Image>();
                    Assert.AreEqual(isPlay ? "btn_cyan" : "btn_dark", image.sprite.name, name + ": khung viền neon trơn như nút Pause" + LabelsHint);
                    Assert.AreEqual(Image.Type.Sliced, image.type, name + ": khung phải giữ góc vát khi kéo giãn" + LabelsHint);
                    Assert.Greater(image.pixelsPerUnitMultiplier, 1f, name + ": góc vát phải thu theo chiều cao nút" + LabelsHint);
                    Assert.AreEqual(MenuButtonLayout.GetY(name), ((RectTransform)button.transform).anchoredPosition.y, 0.5f, name + ": chỗ trong cột" + LabelsHint);
                    Vector2 size = ((RectTransform)button.transform).sizeDelta;
                    Assert.AreEqual(MenuButtonLayout.ButtonSize.x * scale, size.x, 0.5f, name + ": cỡ khung" + LabelsHint);
                    Assert.AreEqual(MenuButtonLayout.ButtonSize.y * scale, size.y, 0.5f, name + ": cỡ khung" + LabelsHint);

                    TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(false);
                    Assert.AreEqual(1, labels.Length, name + ": đúng 1 chữ đang bật" + LabelsHint);
                    TMP_Text label = labels[0];

                    LocalizedText localized = label.GetComponent<LocalizedText>();
                    Assert.IsNotNull(localized, name + ": chữ chưa gắn mã dịch" + LabelsHint);
                    Assert.AreEqual(MenuButtonLayout.GetKey(name), localized.Key, name);
                    Assert.AreEqual(Loc.Get(MenuButtonLayout.GetKey(name)), label.text, name + ": chữ theo ngôn ngữ " + language);

                    Assert.AreEqual(area.min.x, label.rectTransform.anchorMin.x, 0.001f, name + ": ô chữ giữa khung" + LabelsHint);
                    Assert.AreEqual(area.min.y, label.rectTransform.anchorMin.y, 0.001f, name + LabelsHint);
                    Assert.AreEqual(area.max.x, label.rectTransform.anchorMax.x, 0.001f, name + LabelsHint);
                    Assert.AreEqual(area.max.y, label.rectTransform.anchorMax.y, 0.001f, name + LabelsHint);
                    Assert.AreEqual(MenuButtonLayout.LabelFontSize * scale, label.fontSize, 0.01f, name + ": cỡ chữ" + LabelsHint);

                    label.ForceMeshUpdate();
                    Rect box = label.rectTransform.rect;
                    Assert.IsFalse(label.isTextOverflowing, name + ": chữ tràn ô (" + language + ")" + LabelsHint);
                    Assert.LessOrEqual(label.preferredWidth, box.width + 0.5f, name + ": chữ rộng hơn lòng khung (" + language + ")" + LabelsHint);
                    Assert.LessOrEqual(label.preferredHeight, box.height + 0.5f, name + ": ô chữ thấp hơn dòng chữ" + LabelsHint);
                    Assert.AreEqual(TextAlignmentOptions.Capline, label.alignment, name + ": chữ in hoa canh giữa vùng đã xóa" + LabelsHint);
                    StringAssert.StartsWith("ChakraPetch", label.font.name, name);
                }

                Assert.IsNotNull(Find("PlayButton").GetComponent<UiPulse>(), "PLAY giữ hiệu ứng thở");

                var playRt = (RectTransform)Find("PlayButton").transform;
                var shopRt = (RectTransform)Find("LoadGameButton").transform;
                var pill = (RectTransform)Object.FindAnyObjectByType<Canvas>().transform.Find("BestWavePill");
                float playBottom = playRt.anchoredPosition.y - playRt.sizeDelta.y * 0.5f;
                if (pill != null)
                {
                    var playCorners = new Vector3[4];
                    var pillCorners = new Vector3[4];
                    playRt.GetWorldCorners(playCorners);
                    pill.GetWorldCorners(pillCorners);
                    Assert.Greater(pillCorners[0].x, playCorners[2].x, "Viên BEST WAVE nằm góc phải, không chồng cột nút");
                    TMP_Text best = Object.FindAnyObjectByType<BestWaveText>(FindObjectsInactive.Include).GetComponent<TMP_Text>();
                    Assert.LessOrEqual(best.GetPreferredValues(Loc.Format("menu.bestwave", 100)).x, pill.rect.width - 40f, "Chữ vừa viên BEST WAVE");
                }
                Assert.GreaterOrEqual(playBottom, shopRt.anchoredPosition.y + shopRt.sizeDelta.y * 0.5f + 2f, "CHƠI MỚI chồng CHƠI TIẾP" + LabelsHint);
            }
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }

    [UnityTest]
    public IEnumerator MenuButtons_Compact_TextFillsFrame_BoldOutline()
    {
        const string LabelsHint = " — chạy Tools > Chumn Language > Menu Button Labels";
        yield return LoadMenu();

        float longest = 0f;
        float box = 0f;
        foreach (string name in MenuButtonLayout.Buttons)
        {
            TMP_Text label = Find(name).transform.Find("Label").GetComponent<TMP_Text>();
            float scale = name == "PlayButton" ? MenuButtonLayout.PlayScale : 1f;
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
                longest = Mathf.Max(longest, label.GetPreferredValues(Loc.Resolve(Loc.Table, MenuButtonLayout.GetKey(name), language)).x / scale);
            if (name != "PlayButton")
                box = label.rectTransform.rect.width;

            Material material = label.fontSharedMaterial;
            Assert.GreaterOrEqual(material.GetFloat(ShaderUtilities.ID_FaceDilate), 0.1f, name + ": nét chữ chưa dày hơn" + LabelsHint);
            Assert.Greater(material.GetFloat(ShaderUtilities.ID_OutlineWidth), 0f, name + ": chữ chưa có viền tối" + LabelsHint);
        }

        Assert.LessOrEqual(box, longest * 1.15f, "Khung còn rộng hơn chữ dài nhất quá nhiều (ô " + box + ", chữ " + longest + ")" + LabelsHint);

        string[] column = { "LoadGameButton", "SkinButton", "HowToPlayButton", "SettingsButton", "QuitButton" };
        for (int i = 0; i + 1 < column.Length; i++)
        {
            var upper = (RectTransform)Find(column[i]).transform;
            var lower = (RectTransform)Find(column[i + 1]).transform;
            float gap = (upper.anchoredPosition.y - upper.sizeDelta.y / 2f) - (lower.anchoredPosition.y + lower.sizeDelta.y / 2f);
            Assert.That(gap, Is.InRange(10f, 20f), column[i] + " → " + column[i + 1] + ": khoảng cách giữa 2 nút" + LabelsHint);
        }
    }

    [UnityTest]
    public IEnumerator ChapterCards_NumberFollowsLanguage([Values(GameLanguage.Vietnamese, GameLanguage.English)] GameLanguage language)
    {
        Loc.SetLanguage(language);
        try
        {
            yield return LoadMenu();
            Menu.PlayGame();
            yield return new WaitForSecondsRealtime(0.4f);

            int checkedCards = 0;
            foreach (Button card in Menu.chapterSelectPanel.GetComponentsInChildren<Button>(false).Where(b => b.name.StartsWith("ChapterCard")))
            {
                int number = int.Parse(card.name.Substring("ChapterCard".Length));
                TMP_Text label = card.transform.Find("Number").GetComponent<TMP_Text>();
                Assert.AreEqual(Loc.Format("chapter.number", number), label.text, card.name + " (" + language + ")" + SetupHint);
                checkedCards++;
            }

            Assert.Greater(checkedCards, 0, "Không có thẻ chương nào đang hiện");
        }
        finally
        {
            PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
        }
    }

    [UnityTest]
    public IEnumerator SkinCards_PreviewInsideCard_ChumnCentered([Values(SkinTarget.Chumn, SkinTarget.Ship)] SkinTarget target)
    {
        yield return LoadMenu();
        Find("SkinButton").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);

        SkinPanel panel = Menu.skinPanel.GetComponent<SkinPanel>();
        panel.ShowTarget(target);
        yield return null;

        int checkedCards = 0;
        foreach (Button card in Menu.skinPanel.GetComponentsInChildren<Button>(false).Where(b => b.name.StartsWith("SkinCard")))
        {
            Image preview = card.transform.Find("Preview").GetComponent<Image>();
            RectTransform name = (RectTransform)card.transform.Find("Name");
            Assert.IsNotNull(preview.sprite, card.name + ": chưa có hình xem trước" + SetupHint);

            Rect cardRect = WorldRect((RectTransform)card.transform);
            Rect box = WorldRect(preview.rectTransform);
            Vector2 spriteSize = preview.sprite.rect.size;
            float scale = Mathf.Min(box.width / spriteSize.x, box.height / spriteSize.y);
            float drawnHalf = spriteSize.y * scale * 0.5f;
            float top = box.center.y + drawnHalf, bottom = box.center.y - drawnHalf;
            float unit = cardRect.height / ((RectTransform)card.transform).rect.height;
            float nameTop = WorldRect(name).yMax;

            Assert.LessOrEqual(top, cardRect.yMax - 30f * unit, card.name + ": hình chạm viền trên thẻ (" + target + ")" + SetupHint);
            Assert.GreaterOrEqual(bottom, nameTop + 10f * unit, card.name + ": hình chạm chữ tên (" + target + ")" + SetupHint);
            if (target == SkinTarget.Chumn)
            {
                float freeMiddle = (cardRect.yMax - 20f * unit + nameTop) * 0.5f;
                Assert.AreEqual(freeMiddle, (top + bottom) * 0.5f, 8f * unit, card.name + ": Chumn chưa cân giữa khung" + SetupHint);
            }

            checkedCards++;
        }

        Assert.Greater(checkedCards, 0, "Không có thẻ skin nào đang hiện");
    }

    [UnityTest]
    public IEnumerator ShopPanel_TitleIsShop()
    {
        yield return LoadMenu();
        Assert.IsNotNull(Menu.skinPanel, "MainMenuManager chưa gán skinPanel" + SetupHint);

        TMP_Text title = Menu.skinPanel.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Title");
        Assert.IsNotNull(title, "Bảng thiếu chữ Title" + SetupHint);
        Assert.AreEqual("SHOP", title.text, "Tiêu đề bảng phải là SHOP" + SetupHint);
    }

    [UnityTest]
    public IEnumerator SkinButton_InMenuColumn_BelowPanels()
    {
        yield return LoadMenu();
        Button skin = Find("SkinButton");
        Assert.IsNotNull(skin, "Thiếu SkinButton" + SetupHint);
        var canvas = (RectTransform)skin.GetComponent<Image>().canvas.rootCanvas.transform;

        string[] column = { "PlayButton", "LoadGameButton", "SkinButton", "HowToPlayButton", "SettingsButton", "QuitButton" };
        var rects = new Rect[column.Length];
        for (int i = 0; i < column.Length; i++)
        {
            Button button = Find(column[i]);
            Assert.IsNotNull(button, "Thiếu " + column[i]);
            var rt = (RectTransform)button.transform;
            Assert.AreEqual(canvas, rt.parent, column[i] + " phải là con trực tiếp của Canvas");
            Rect r = rt.rect;
            r.position += (Vector2)rt.localPosition;
            rects[i] = r;
        }

        for (int i = 1; i < column.Length; i++)
        {
            Assert.AreEqual(rects[0].center.x, rects[i].center.x, 1f, column[i] + " phải thẳng cột với PLAY" + SetupHint);
            Assert.LessOrEqual(rects[i].yMax, rects[i - 1].yMin + 0.5f, column[i] + " phải nằm dưới " + column[i - 1] + ", không chồng" + SetupHint);
        }

        Assert.GreaterOrEqual(rects[column.Length - 1].yMin, canvas.rect.yMin, "QUIT không được lọt khỏi mép dưới màn hình" + SetupHint);

        foreach (GameObject panel in new[] { Menu.howToPlayPanel, Menu.settingsPanel, Menu.chapterSelectPanel, Menu.skinPanel })
        {
            Assert.IsNotNull(panel, "Thiếu bảng" + SetupHint);
            Transform top = panel.transform;
            while (top.parent != null && top.parent != canvas)
                top = top.parent;
            Assert.Less(skin.transform.GetSiblingIndex(), top.GetSiblingIndex(), "Nút SKIN phải nằm dưới " + panel.name + " (bảng mở thì che nút)" + SetupHint);
        }
    }
}
