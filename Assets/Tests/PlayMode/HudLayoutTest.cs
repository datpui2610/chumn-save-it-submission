using System.Collections;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class HudLayoutTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";
    private static readonly Vector2 Reference = new Vector2(1920f, 1080f);
    private static readonly string[] HudGroups = { "HPBackground", "SkillBar", "WaveHUD", "ChapterProgress", "CoinHUD", "BossHPBackground" };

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

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
    }

    private static RectTransform Canvas()
    {
        return (RectTransform)Object.FindFirstObjectByType<PlanetHealthUI>().transform;
    }

    private static RectTransform Find(string path)
    {
        Transform t = Canvas().Find(path);
        Assert.IsNotNull(t, "Canvas thiếu " + path + SetupHint);
        return (RectTransform)t;
    }

    [UnityTest]
    public IEnumerator CanvasScaler_MatchesHeight()
    {
        yield return LoadGame();

        CanvasScaler scaler = Canvas().GetComponent<CanvasScaler>();
        Assert.AreEqual(1f, scaler.matchWidthOrHeight, 0.001f, "Canvas Scaler phải Match = 1 (theo chiều cao)" + SetupHint);
        Assert.AreEqual(Reference, scaler.referenceResolution);
    }

    [UnityTest]
    public IEnumerator HudElements_AnchoredToCorners()
    {
        yield return LoadGame();

        AssertAnchor("HPBackground", new Vector2(0f, 1f));
        AssertAnchor("SkillBar", new Vector2(0f, 1f));
        AssertAnchor("WaveHUD", new Vector2(1f, 1f));
        AssertAnchor("ChapterProgress", new Vector2(0.5f, 1f));
        AssertAnchor("BossHPBackground", new Vector2(0.5f, 1f));
        AssertAnchor("CoinHUD", new Vector2(1f, 1f));
        AssertAnchor("PauseButton", new Vector2(1f, 1f));
    }

    [UnityTest]
    public IEnumerator HudElements_InsideScreen_NoOverlap_At3Aspects()
    {
        yield return LoadGame();

        foreach (float aspect in new[] { 16f / 10f, 16f / 9f, 21f / 9f })
        {
            Vector2 size = UiLayoutMath.GetCanvasSize(Reference, 1f, aspect);
            (string name, Rect rect)[] items =
            {
                ("Thanh máu", Union(size, "HPBackground", "HPBackground/ShipIcon")),
                ("Ô kỹ năng", RectOf("SkillBar", size)),
                ("Chữ WAVE", RectOf("WaveHUD/WaveText", size)),
                ("Bộ đếm meteor", Union(size, "WaveHUD/MeteorIcon", "WaveHUD/MeteorText")),
                ("Chữ combo", RectOf("WaveHUD/ComboText", size)),
                ("Thanh chương", RectOf("ChapterProgress", size)),
                ("Ô x2 xu", RectOf("CoinHUD/DoublerBadge", size)),
                ("Ô coin", RectOf("CoinHUD", size)),
                ("Nút Pause", RectOf("PauseButton", size)),
                ("Thanh Boss", RectOf("BossHPBackground", size)),
                ("Icon Boss", RectOf("BossHPBackground/BossIcon", size)),
                ("Chữ BOSS", RectOf("BossHPBackground/BossName", size)),
                ("Số máu Boss", RectOf("BossHPBackground/BossHPText", size))
            };

            string label = "tỉ lệ " + aspect.ToString("0.00") + ": ";
            for (int i = 0; i < items.Length; i++)
            {
                Assert.IsTrue(UiLayoutMath.IsInside(items[i].rect, size, 0f), label + items[i].name + " ra ngoài màn " + items[i].rect);

                for (int j = i + 1; j < items.Length; j++)
                {
                    Assert.IsFalse(UiLayoutMath.Overlaps(items[i].rect, items[j].rect),
                        label + items[i].name + " chồng " + items[j].name + " (" + items[i].rect + " / " + items[j].rect + ")");
                }
            }
        }
    }

    [UnityTest]
    public IEnumerator HudGraphics_DoNotBlockClicks_ExceptPause()
    {
        yield return LoadGame();

        foreach (string group in HudGroups)
        {
            foreach (Graphic g in Find(group).GetComponentsInChildren<Graphic>(true))
                Assert.IsFalse(g.raycastTarget, group + "/" + g.name + " đang chặn chuột (bắn súng gần HUD sẽ bị chặn)" + SetupHint);
        }

        Assert.IsTrue(Find("PauseButton").GetComponent<Image>().raycastTarget, "Nút Pause phải bấm được");
    }

    [UnityTest]
    public IEnumerator HpBars_FillAndTrack_StayUnderFrame()
    {
        yield return LoadGame();

        if (!File.Exists("Assets/Art/UI/Kit/bar.png"))
            Assert.Ignore("Chưa có UI kit (bỏ qua kiểm tra khung)");

        foreach ((string bar, string prefix) in new[] { ("HPBackground", "HP"), ("BossHPBackground", "BossHP") })
        {
            float unit = 1f / Find(bar + "/" + prefix + "Frame").GetComponent<Image>().pixelsPerUnitMultiplier;

            foreach (string part in new[] { "Track", "Trail", "Fill" })
            {
                RectTransform rt = Find(bar + "/" + prefix + part);
                string label = prefix + part;

                Assert.GreaterOrEqual(rt.offsetMin.y, 14f * unit, label + " lòi xuống dưới khung" + SetupHint);
                Assert.LessOrEqual(rt.offsetMin.y, 28f * unit, label + " hở khe dưới" + SetupHint);
                Assert.GreaterOrEqual(-rt.offsetMax.y, 14f * unit, label + " lòi lên trên khung" + SetupHint);
                Assert.LessOrEqual(-rt.offsetMax.y, 28f * unit, label + " hở khe trên" + SetupHint);
                Assert.GreaterOrEqual(rt.offsetMin.x, 60f * unit, label + " lòi qua góc trái khung" + SetupHint);
                Assert.LessOrEqual(rt.offsetMin.x, 78f * unit, label + " hở khe trái" + SetupHint);
                Assert.GreaterOrEqual(-rt.offsetMax.x, 60f * unit, label + " lòi qua góc phải khung" + SetupHint);
                Assert.LessOrEqual(-rt.offsetMax.x, 78f * unit, label + " hở khe phải" + SetupHint);
            }
        }
    }

    [UnityTest]
    public IEnumerator LockedSkillSlot_TextsReadable_AndFit([Values("Q", "E", "R")] string keyName)
    {
        yield return LoadGame();
        yield return null;

        string slotPath = "SkillBar/SkillSlot" + keyName;
        RectTransform slot = Find(slotPath);
        float groupAlpha = slot.GetComponent<CanvasGroup>().alpha;
        var slotCorners = new Vector3[4];
        slot.GetWorldCorners(slotCorners);

        TMP_Text locked = Find(slotPath + "/LockedText").GetComponent<TMP_Text>();
        TMP_Text key = Find(slotPath + "/KeyLabel").GetComponent<TMP_Text>();
        Assert.AreEqual(keyName, key.text, "Chữ phím trên ô");

        Assert.IsTrue(locked.enabled, "Chưa mua Khiên phải hiện LOCKED");
        Assert.GreaterOrEqual(groupAlpha * locked.alpha, 0.5f, "Chữ LOCKED quá mờ");
        Assert.GreaterOrEqual(groupAlpha * key.alpha, 0.5f, "Chữ Q quá mờ");

        foreach (TMP_Text text in new[] { locked, key })
        {
            text.ForceMeshUpdate();
            Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + 0.5f, text.name + " rộng hơn ô chứa" + SetupHint);
            Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 0.5f, text.name + " cao hơn ô chứa" + SetupHint);
        }

        var lockedCorners = new Vector3[4];
        locked.rectTransform.GetWorldCorners(lockedCorners);
        Assert.LessOrEqual(lockedCorners[1].y, slotCorners[0].y + 0.01f, "LOCKED phải nằm dưới ô, không đè lên hình Khiên" + SetupHint);
    }

    [UnityTest]
    public IEnumerator SkillKeys_BigLetterOnDarkBadge_NotDimmedWhenLocked([Values("Q", "E", "R")] string keyName)
    {
        const float minFontSize = 26f;
        const float minContrast = 7f;
        const float fullyVisible = 0.95f;

        yield return LoadGame();
        yield return null;

        string slotPath = "SkillBar/SkillSlot" + keyName;
        RectTransform badgeRect = Find(slotPath + "/KeyBadge");
        Image badge = badgeRect.GetComponent<Image>();
        TMP_Text key = Find(slotPath + "/KeyLabel").GetComponent<TMP_Text>();

        Assert.GreaterOrEqual(key.fontSize, minFontSize, "Chữ phím quá nhỏ" + SetupHint);
        Assert.GreaterOrEqual(badge.color.a, 0.9f, "Nền chữ phải gần như đặc" + SetupHint);
        Assert.GreaterOrEqual(ContrastRatio(key.color, badge.color), minContrast, "Chữ không nổi trên nền" + SetupHint);
        Assert.IsNotNull(badge.GetComponent<Outline>(), "Nền chữ cần viền để tách khỏi hình kỹ năng" + SetupHint);
        Assert.Less(badge.transform.GetSiblingIndex(), key.transform.GetSiblingIndex(), "Nền phải nằm dưới chữ");

        var badgeCorners = new Vector3[4];
        var keyCorners = new Vector3[4];
        badgeRect.GetWorldCorners(badgeCorners);
        key.rectTransform.GetWorldCorners(keyCorners);
        Assert.AreEqual((badgeCorners[0] + badgeCorners[2]) / 2f, (keyCorners[0] + keyCorners[2]) / 2f, "Chữ phải nằm giữa nền");

        Assert.Less(Find(slotPath).GetComponent<Image>().canvasRenderer.GetInheritedAlpha(), 0.7f, "Chưa mua thì ô vẫn mờ");
        Assert.GreaterOrEqual(key.canvasRenderer.GetInheritedAlpha(), fullyVisible, "Chữ phím không được mờ theo ô" + SetupHint);
        Assert.GreaterOrEqual(badge.canvasRenderer.GetInheritedAlpha(), fullyVisible, "Nền chữ không được mờ theo ô" + SetupHint);
    }

    private static float ContrastRatio(Color a, Color b)
    {
        float lighter = Mathf.Max(Luminance(a), Luminance(b));
        float darker = Mathf.Min(Luminance(a), Luminance(b));
        return (lighter + 0.05f) / (darker + 0.05f);
    }

    private static float Luminance(Color c)
    {
        return 0.2126f * Mathf.GammaToLinearSpace(c.r) + 0.7152f * Mathf.GammaToLinearSpace(c.g) + 0.0722f * Mathf.GammaToLinearSpace(c.b);
    }

    [UnityTest]
    public IEnumerator SkillSlots_SitBalancedUnderHealthBar()
    {
        yield return LoadGame();
        yield return null;

        RectTransform hp = Find("HPBackground");
        float unit = hp.lossyScale.x;

        var hpCorners = new Vector3[4];
        var q = new Vector3[4];
        var e = new Vector3[4];
        var r = new Vector3[4];
        var rBadge = new Vector3[4];
        hp.GetWorldCorners(hpCorners);
        Find("SkillBar/SkillSlotQ").GetWorldCorners(q);
        Find("SkillBar/SkillSlotE").GetWorldCorners(e);
        Find("SkillBar/SkillSlotR").GetWorldCorners(r);
        Find("SkillBar/SkillSlotR/KeyBadge").GetWorldCorners(rBadge);

        Assert.AreEqual(hpCorners[0].x, q[0].x, 1f * unit, "Ô Q phải thẳng mép trái thanh máu" + SetupHint);
        Assert.AreEqual(hpCorners[2].x, rBadge[2].x, 1f * unit, "Nền chữ R phải thẳng mép phải thanh máu" + SetupHint);
        Assert.AreEqual(e[0].x - q[2].x, r[0].x - e[2].x, 1f * unit, "Khoảng cách giữa các ô phải đều");

        float gap = (hpCorners[0].y - rBadge[2].y) / unit;
        Assert.GreaterOrEqual(gap, 12f, "Nền chữ quá sát thanh máu" + SetupHint);
        Assert.LessOrEqual(gap, 24f, "Ô kỹ năng quá xa thanh máu" + SetupHint);
    }

    [UnityTest]
    public IEnumerator SkillSlots_SideBySide_NoOverlap_BoundToRightSkill()
    {
        yield return LoadGame();
        yield return null;

        string[] keys = { "Q", "E", "R" };
        System.Type[] skills = { typeof(ShieldSkill), typeof(BombSkill), typeof(SlowTimeSkill) };

        for (int i = 0; i < keys.Length; i++)
        {
            SkillSlotUI ui = Find("SkillBar/SkillSlot" + keys[i]).GetComponent<SkillSlotUI>();
            FieldInfo field = typeof(SkillSlotUI).GetField("skill", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsInstanceOf(skills[i], field.GetValue(ui), "Ô " + keys[i] + " nối sai kỹ năng");
        }

        for (int i = 0; i < keys.Length - 1; i++)
        {
            var left = new Vector3[4];
            var right = new Vector3[4];

            Find("SkillBar/SkillSlot" + keys[i] + "/LockedText").GetWorldCorners(left);
            Find("SkillBar/SkillSlot" + keys[i + 1] + "/LockedText").GetWorldCorners(right);
            Assert.LessOrEqual(left[2].x, right[0].x + 0.01f, "Chữ LOCKED ô " + keys[i] + " đè ô bên cạnh");

            Find("SkillBar/SkillSlot" + keys[i]).GetWorldCorners(left);
            Find("SkillBar/SkillSlot" + keys[i + 1]).GetWorldCorners(right);
            Assert.Less(left[2].x, right[0].x, "Ô " + keys[i] + " đè ô bên cạnh");

            Find("SkillBar/SkillSlot" + keys[i] + "/KeyBadge").GetWorldCorners(left);
            Assert.Less(left[2].x, right[0].x, "Nền chữ " + keys[i] + " đè ô bên cạnh");
            Find("SkillBar/SkillSlot" + keys[i]).GetWorldCorners(left);
            Assert.AreEqual(left[0].y, right[0].y, 0.01f, "3 ô phải thẳng hàng");
        }
    }

    [UnityTest]
    public IEnumerator PauseButton_Click_PausesGame()
    {
        yield return LoadGame();

        GameObject button = Find("PauseButton").gameObject;
        ExecuteEvents.Execute(button, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        yield return null;

        Assert.IsTrue(Object.FindFirstObjectByType<PauseManager>().IsPaused, "Bấm nút II phải Pause");
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator HudTexts_UseUiFont_WhenAvailable()
    {
        yield return LoadGame();

        if (!File.Exists("Assets/Fonts/ChakraPetch-Bold SDF.asset"))
            Assert.Ignore("Chưa có font Chakra Petch (bỏ qua kiểm tra font)");

        foreach (string group in HudGroups)
        {
            foreach (TMP_Text text in Find(group).GetComponentsInChildren<TMP_Text>(true))
                StringAssert.StartsWith("ChakraPetch", text.font.name, group + "/" + text.name + " chưa dùng font Chakra Petch" + SetupHint);
        }
    }

    private static void AssertAnchor(string path, Vector2 anchor)
    {
        RectTransform rt = Find(path);
        Assert.AreEqual(anchor, rt.anchorMin, path + " neo sai" + SetupHint);
        Assert.AreEqual(anchor, rt.anchorMax, path + " neo sai" + SetupHint);
    }

    private static Rect RectOf(string path, Vector2 canvasSize)
    {
        return UiLayoutMath.GetRectInCanvas(Find(path), Canvas(), canvasSize);
    }

    private static Rect Union(Vector2 canvasSize, params string[] paths)
    {
        Rect result = RectOf(paths[0], canvasSize);
        for (int i = 1; i < paths.Length; i++)
            result = UiLayoutMath.Union(result, RectOf(paths[i], canvasSize));
        return result;
    }

    [UnityTest]
    public IEnumerator SkillSlots_OpaqueBackplate_BehindIcon([Values("Q", "E", "R")] string keyName)
    {
        yield return LoadGame();
        yield return null;

        string slotPath = "SkillBar/SkillSlot" + keyName;
        RectTransform plateRect = Find(slotPath + "/Backplate");
        Assert.IsNotNull(plateRect, "Ô " + keyName + " thiếu nền Backplate" + SetupHint);
        Image plate = plateRect.GetComponent<Image>();
        Assert.GreaterOrEqual(plate.color.a, 0.85f, "Nền ô phải đục" + SetupHint);
        Assert.Less(Luminance(plate.color), 0.05f, "Nền ô phải tối để icon nổi" + SetupHint);
        Assert.AreEqual(0, plateRect.GetSiblingIndex(), "Nền nằm dưới icon và mọi thứ khác trong ô");
        Assert.GreaterOrEqual(plate.canvasRenderer.GetInheritedAlpha(), 0.95f, "Nền không mờ theo ô khi chưa mua" + SetupHint);

        RectTransform slot = Find(slotPath);
        Assert.LessOrEqual(plateRect.rect.width, slot.rect.width, "Nền nằm trong khung ô");
        Assert.GreaterOrEqual(plateRect.rect.width, slot.rect.width * 0.75f, "Nền phủ gần hết lòng ô");
    }
}
