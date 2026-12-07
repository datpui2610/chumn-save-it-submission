using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnHowToPlaySetup
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string TablePath = "Assets/Resources/Localization/strings.txt";
    private const string KeySpritePath = "Assets/Art/UI/Flat/flat_round.png";
    public const string FrameName = "HowToPlayFrame";
    private const string CloseName = "BackButton";

    private const float FrameBorderScale = 1.5f;
    private static readonly Vector2 FrameSize = new Vector2(1120f, 860f);
    private static readonly Vector2 TitlePosition = new Vector2(0f, 338f);
    private static readonly Vector2 TitleSize = new Vector2(860f, 80f);
    private static readonly Vector2 ClosePosition = new Vector2(484f, 344f);
    private static readonly Vector2 CloseSize = new Vector2(72f, 72f);

    private const float FirstRowY = 240f;
    private const float RowStep = 88f;
    private const float KeysRight = -130f;
    private const float KeyHeight = 56f;
    private const float KeyGap = 12f;
    private const float KeyFontSize = 24f;
    private const float TextLeft = -90f;
    private const float TextWidth = 560f;
    private const float RowTextSize = 30f;
    private static readonly Vector2 DividerSize = new Vector2(980f, 2f);
    private static readonly Vector2 GoalPosition = new Vector2(0f, -332f);
    private static readonly Vector2 GoalSize = new Vector2(980f, 90f);

    private static readonly Color KeyColor = UiPalette.NeonDeep;
    private static readonly Color DividerColor = new Color(UiPalette.Neon.r, UiPalette.Neon.g, UiPalette.Neon.b, 0.18f);

    private static readonly (string key, (string label, float width)[] caps)[] Rows =
    {
        ("htp.move", new[] { ("A", 56f), ("D", 56f) }),
        ("htp.jump", new[] { ("SPACE", 160f) }),
        ("htp.slash", new[] { ("htp.leftclick", 230f) }),
        ("htp.shoot", new[] { ("htp.rightclick", 230f) }),
        ("htp.skills", new[] { ("Q", 56f), ("E", 56f), ("R", 56f) }),
        ("htp.pause", new[] { ("ESC", 100f) })
    };

    [MenuItem("Tools/Chumn UI/Rebuild How To Play")]
    private static void Rebuild()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(MainMenuScenePath);
        MainMenuManager menu = scene.isLoaded
            ? scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<MainMenuManager>(true)).FirstOrDefault(found => found != null)
            : null;
        if (menu == null)
        {
            Debug.LogError("[Chumn UI] Mở scene MainMenu trước rồi chạy lại.");
            return;
        }

        if (!Apply(menu))
            return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Chumn UI] ✅ Xong! Bảng How To Play 1 trang. Scene MainMenu đã lưu.");
    }

    public static bool Apply(MainMenuManager menu)
    {
        GameObject panel = menu.howToPlayPanel;
        Button close = panel != null ? panel.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == CloseName) : null;
        if (close == null)
        {
            Debug.LogError("[Chumn UI] How To Play thiếu bảng hoặc nút " + CloseName + ".");
            return false;
        }

        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(panel);
        close.transform.SetParent(panel.transform, false);
        for (int i = panel.transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = panel.transform.GetChild(i).gameObject;
            if (child != close.gameObject)
                Object.DestroyImmediate(child);
        }

        Image backdrop = ChumnUiTheme.GetOrAdd<Image>(panel);
        backdrop.sprite = null;
        backdrop.color = UiPalette.Backdrop;
        backdrop.raycastTarget = true;
        EditorUtility.SetDirty(backdrop);

        Image frame = NewImage(FrameName, panel.transform, FrameSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(frame, "panel");
        frame.pixelsPerUnitMultiplier = FrameBorderScale;

        LocTable table = LocTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath).text);
        TMP_Text title = NewText("Title", frame.transform, "htp.title", table, TitleSize, TitlePosition, UiPalette.TitleSize, true, UiPalette.Neon);
        title.characterSpacing = 2f;

        Sprite keySprite = AssetDatabase.LoadAssetAtPath<Sprite>(KeySpritePath);
        for (int i = 0; i < Rows.Length; i++)
            BuildRow(frame.transform, i, keySprite, table);

        TMP_Text goal = NewText("Goal", frame.transform, "htp.goal", table, GoalSize, GoalPosition, UiPalette.BodySize, false, UiPalette.Gold);
        goal.textWrappingMode = TextWrappingModes.Normal;

        PlaceClose(close, frame.transform);

        UiPanelTransition transition = ChumnUiTheme.GetOrAdd<UiPanelTransition>(panel);
        var so = new SerializedObject(transition);
        so.FindProperty("content").objectReferenceValue = frame.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(panel);
        return true;
    }

    private static void BuildRow(Transform frame, int index, Sprite keySprite, LocTable table)
    {
        (string key, (string label, float width)[] caps) = Rows[index];
        RectTransform row = NewRect("Row_" + key.Substring("htp.".Length), frame, new Vector2(DividerSize.x, RowStep), new Vector2(0f, FirstRowY - index * RowStep));

        float x = KeysRight - caps.Sum(c => c.width) - KeyGap * (caps.Length - 1);
        foreach ((string label, float width) in caps)
        {
            Image cap = NewImage("Key", row, new Vector2(width, KeyHeight), new Vector2(x + width * 0.5f, 0f));
            cap.sprite = keySprite;
            cap.type = Image.Type.Sliced;
            cap.color = KeyColor;
            NewText("Label", cap.transform, label, table, new Vector2(width, KeyHeight), Vector2.zero, KeyFontSize, true, UiPalette.Text);
            x += width + KeyGap;
        }

        TMP_Text text = NewText("Text", row, key, table, new Vector2(TextWidth, RowStep - 8f), new Vector2(TextLeft + TextWidth * 0.5f, 0f), RowTextSize, false, UiPalette.Text);
        text.alignment = TextAlignmentOptions.MidlineLeft;

        Image divider = NewImage("Divider", row, DividerSize, new Vector2(0f, -RowStep * 0.5f));
        divider.color = DividerColor;
    }

    private static void PlaceClose(Button button, Transform frame)
    {
        var rt = (RectTransform)button.transform;
        rt.SetParent(frame, false);
        rt.SetAsLastSibling();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = CloseSize;
        rt.anchoredPosition = ClosePosition;
        rt.localScale = Vector3.one;

        ChumnUiTheme.ApplyKit(button.GetComponent<Image>(), "btn_close");
        ChumnUiTheme.AddFeedback(button, false, true);
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return rt;
    }

    private static Image NewImage(string name, Transform parent, Vector2 size, Vector2 position)
    {
        Image image = NewRect(name, parent, size, position).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, string content, LocTable table, Vector2 size, Vector2 position, float fontSize, bool bold, Color color)
    {
        bool localized = content.StartsWith("htp.");
        TextMeshProUGUI text = NewRect(name, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = localized ? Loc.Resolve(table, content, GameLanguage.English) : content;
        ChumnUiTheme.StyleText(text, fontSize, bold, color, false);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;

        if (localized)
        {
            var so = new SerializedObject(text.gameObject.AddComponent<LocalizedText>());
            so.FindProperty("key").stringValue = content;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        return text;
    }
}
