using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnSaveMenuSetup
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string TablePath = "Assets/Resources/Localization/strings.txt";
    private const string LoadButtonName = "LoadGameButton";
    private const string SlotPanelName = "SaveSlotPanel";
    private const string CodePanelName = "CheatCodePanel";
    private const string CodeButtonName = "CodeButton";
    private const string SlotLabelName = "SaveSlotLabel";

    private static readonly Vector2 SlotFrameSize = new Vector2(1200f, 680f);
    private static readonly Vector2 SlotTitlePosition = new Vector2(0f, 260f);
    private static readonly Vector2 SlotTitleSize = new Vector2(900f, 80f);
    private static readonly Vector2 SlotClosePosition = new Vector2(524f, 264f);
    private static readonly Vector2 SlotCardSize = new Vector2(350f, 360f);
    private static readonly float[] SlotCardX = { -370f, 0f, 370f };
    private const float SlotCardY = -5f;
    private const float SlotDeleteY = -240f;
    private static readonly Vector2 SlotDeleteSize = new Vector2(180f, 54f);
    private static readonly Vector2 SlotLineSize = new Vector2(310f, 50f);
    private static readonly Vector2 SlotInfoSize = new Vector2(310f, 100f);

    private static readonly Vector2 ConfirmSize = new Vector2(860f, 380f);
    private static readonly Vector2 ConfirmTextSize = new Vector2(760f, 110f);
    private static readonly Vector2 ConfirmButtonSize = new Vector2(360f, 76f);

    private static readonly Vector2 CodeFrameSize = new Vector2(860f, 520f);
    private static readonly Vector2 CodeFieldSize = new Vector2(600f, 76f);
    private static readonly Vector2 CodeLineSize = new Vector2(760f, 50f);

    private static readonly Vector2 CodeButtonPosition = new Vector2(-390f, 400f);
    private static readonly Vector2 CodeButtonSize = new Vector2(210f, 58f);
    private static readonly Vector2 SlotLabelPosition = new Vector2(-60f, -82f);
    private static readonly Vector2 SlotLabelSize = new Vector2(380f, 40f);

    [MenuItem("Tools/Chumn Chapter/Setup Save + Code Panels")]
    private static void Menu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Save] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        MainMenuManager menu = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<MainMenuManager>(true)).First(m => m != null);
        Build(menu.howToPlayPanel.transform.parent, menu, ChumnProgressMenuSetup.LoadChapters(), ChumnProgressMenuSetup.EnsureSkinAssets());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Chumn Save] ✅ Bảng ô lưu + bảng nhập mã + nút CHƠI TIẾP. Chạy tiếp Tools > Chumn Language > Menu Button Labels.");
    }

    public static void Build(Transform canvas, MainMenuManager menu, ChapterData[] chapters, SkinData[] skins)
    {
        LocTable table = LocTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath).text);

        CanvasGroup load = BuildLoadButton(canvas, menu);
        SaveSlotLabel label = BuildSlotLabel(canvas, load.transform);
        GameObject slots = BuildSlotPanel(canvas, menu, chapters.Length, table);
        BuildCodeButton(menu, table);
        GameObject codes = BuildCodePanel(canvas, menu, chapters, skins, table);

        var so = new SerializedObject(menu);
        so.FindProperty("saveSlotPanel").objectReferenceValue = slots;
        so.FindProperty("codePanel").objectReferenceValue = codes;
        so.FindProperty("loadGameGroup").objectReferenceValue = load;
        so.FindProperty("slotLabel").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static CanvasGroup BuildLoadButton(Transform canvas, MainMenuManager menu)
    {
        Transform play = canvas.Find("PlayButton");
        SetClick(play.GetComponent<Button>(), menu.OpenNewGame);

        Transform existing = canvas.Find(LoadButtonName);
        if (existing == null)
        {
            existing = Object.Instantiate(canvas.Find("SkinButton").gameObject, canvas).transform;
            existing.name = LoadButtonName;
        }

        Button button = existing.GetComponent<Button>();
        SetClick(button, menu.OpenLoadGame);
        ChumnUiTheme.GetOrAdd<EventTrigger>(existing.gameObject);
        ChumnUiTheme.AddFeedback(button, false, true);

        existing.SetAsLastSibling();
        existing.SetSiblingIndex(play.GetSiblingIndex() + 1);
        return ChumnUiTheme.GetOrAdd<CanvasGroup>(existing.gameObject);
    }

    private static void SetClick(Button button, UnityEngine.Events.UnityAction action)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static SaveSlotLabel BuildSlotLabel(Transform canvas, Transform below)
    {
        Transform old = canvas.Find(SlotLabelName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        TMP_Text text = ChumnProgressMenuSetup.NewText(SlotLabelName, canvas, "", SlotLabelSize, Vector2.zero, UiPalette.CaptionSize, true, UiPalette.Text);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = Vector2.one;
        text.rectTransform.anchoredPosition = SlotLabelPosition;
        text.transform.SetSiblingIndex(below.GetSiblingIndex() + 1);
        return text.gameObject.AddComponent<SaveSlotLabel>();
    }

    private static GameObject BuildSlotPanel(Transform canvas, MainMenuManager menu, int chapterCount, LocTable table)
    {
        GameObject panel = ChumnProgressMenuSetup.FindOrCreatePanel(canvas, SlotPanelName);
        Transform frame = ChumnProgressMenuSetup.BuildFrame(panel, "SaveSlotBackdrop", SlotFrameSize, out CanvasGroup backdrop);
        TMP_Text title = ChumnProgressMenuSetup.NewText("Title", frame, "-", SlotTitleSize, SlotTitlePosition, UiPalette.TitleSize, true, UiPalette.Neon);
        Button close = ChumnProgressMenuSetup.NewCloseButton("SaveSlotCloseButton", frame, SlotClosePosition);

        SaveSlotPanel logic = ChumnUiTheme.GetOrAdd<SaveSlotPanel>(panel);
        var so = new SerializedObject(logic);
        SerializedProperty array = so.FindProperty("slots");
        array.arraySize = GameSave.SlotCount;

        for (int i = 0; i < GameSave.SlotCount; i++)
        {
            Button card = ChumnProgressMenuSetup.NewCardButton("SaveSlotCard" + (i + 1), frame, SlotCardSize, new Vector2(SlotCardX[i], SlotCardY));
            Transform c = card.transform;
            SerializedProperty view = array.GetArrayElementAtIndex(i);
            view.FindPropertyRelative("button").objectReferenceValue = card;
            view.FindPropertyRelative("group").objectReferenceValue = card.gameObject.AddComponent<CanvasGroup>();
            view.FindPropertyRelative("numberText").objectReferenceValue = ChumnProgressMenuSetup.NewText("Number", c, "-", SlotLineSize, new Vector2(0f, 120f), UiPalette.BodySize, true, UiPalette.Gold);
            Button delete = ChumnProgressMenuSetup.NewKitButton("SaveSlotDelete" + (i + 1), frame, "btn_dark", "-", new Vector2(SlotCardX[i], SlotDeleteY), SlotDeleteSize);
            TMP_Text deleteLabel = delete.GetComponentInChildren<TMP_Text>(true);
            deleteLabel.fontSize = UiPalette.CaptionSize;
            deleteLabel.color = UiPalette.Danger;
            SetKey(deleteLabel, "slots.delete", table);
            view.FindPropertyRelative("deleteButton").objectReferenceValue = delete;
            TMP_Text info = ChumnProgressMenuSetup.NewText("Info", c, "-", SlotInfoSize, new Vector2(0f, 30f), UiPalette.BodySize, false, UiPalette.Text);
            view.FindPropertyRelative("infoText").objectReferenceValue = info;
            view.FindPropertyRelative("starLabel").objectReferenceValue = ChumnProgressMenuSetup.NewStarAmount("StarGroup", "Stars", c, new Vector2(0f, -55f), SlotLineSize, new Vector2(34f, 34f), UiPalette.BodySize, UiPalette.Gold);
            view.FindPropertyRelative("currentText").objectReferenceValue = ChumnProgressMenuSetup.NewText("Current", c, "-", SlotLineSize, new Vector2(0f, -125f), UiPalette.CaptionSize, true, UiPalette.Neon);
        }

        RectTransform confirm = ChumnProgressMenuSetup.NewRect("SaveSlotConfirm", frame, SlotFrameSize * 4f, Vector2.zero);
        Image dim = confirm.gameObject.AddComponent<Image>();
        dim.color = UiPalette.Backdrop;
        Image box = ChumnProgressMenuSetup.NewImage("Panel", confirm, ConfirmSize, Vector2.zero);
        ChumnUiTheme.ApplyKit(box, "panel");
        box.pixelsPerUnitMultiplier = 1.5f;
        TMP_Text question = ChumnProgressMenuSetup.NewText("Question", box.transform, "-", ConfirmTextSize, new Vector2(0f, 60f), UiPalette.BodySize, true, UiPalette.Text);
        Button yes = ChumnProgressMenuSetup.NewKitButton("SaveSlotEraseButton", box.transform, "btn_gold", "-", new Vector2(-195f, -85f), ConfirmButtonSize);
        Button no = ChumnProgressMenuSetup.NewKitButton("SaveSlotCancelButton", box.transform, "btn_dark", "-", new Vector2(195f, -85f), ConfirmButtonSize);
        SetKey(no.GetComponentInChildren<TMP_Text>(true), "slots.cancel", table);
        confirm.gameObject.SetActive(false);

        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("confirmRoot").objectReferenceValue = confirm.gameObject;
        so.FindProperty("confirmText").objectReferenceValue = question;
        so.FindProperty("confirmLabel").objectReferenceValue = yes.GetComponentInChildren<TMP_Text>(true);
        so.FindProperty("confirmButton").objectReferenceValue = yes;
        so.FindProperty("cancelButton").objectReferenceValue = no;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("chapterCount").intValue = chapterCount;
        so.FindProperty("menu").objectReferenceValue = menu;
        so.ApplyModifiedPropertiesWithoutUndo();

        ChumnProgressMenuSetup.WireTransition(panel, frame, backdrop);
        panel.SetActive(false);
        return panel;
    }

    private static void BuildCodeButton(MainMenuManager menu, LocTable table)
    {
        Transform settings = menu.settingsPanel.transform.Find("Panel");
        Transform old = settings.Find(CodeButtonName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Button button = ChumnProgressMenuSetup.NewKitButton(CodeButtonName, settings, "btn_dark", "-", CodeButtonPosition, CodeButtonSize);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        label.fontSize = UiPalette.CaptionSize;
        label.rectTransform.offsetMin = new Vector2(12f, 0f);
        label.rectTransform.offsetMax = new Vector2(-12f, 0f);
        SetKey(label, "code.open", table);
        UnityEventTools.AddPersistentListener(button.onClick, menu.OpenCodes);
    }

    private static GameObject BuildCodePanel(Transform canvas, MainMenuManager menu, ChapterData[] chapters, SkinData[] skins, LocTable table)
    {
        GameObject panel = ChumnProgressMenuSetup.FindOrCreatePanel(canvas, CodePanelName);
        Transform frame = ChumnProgressMenuSetup.BuildFrame(panel, "CheatCodeBackdrop", CodeFrameSize, out CanvasGroup backdrop);

        TMP_Text title = ChumnProgressMenuSetup.NewText("Title", frame, "-", new Vector2(560f, 80f), new Vector2(0f, 180f), UiPalette.TitleSize, true, UiPalette.Neon);
        SetKey(title, "code.title", table);
        TMP_Text slot = ChumnProgressMenuSetup.NewText("Slot", frame, "-", CodeLineSize, new Vector2(0f, 110f), UiPalette.CaptionSize, false, UiPalette.TextMuted);
        TMP_InputField input = BuildInput(frame, table);
        TMP_Text result = ChumnProgressMenuSetup.NewText("Result", frame, "-", CodeLineSize, new Vector2(0f, -50f), UiPalette.BodySize, true, UiPalette.Gold);
        Button submit = ChumnProgressMenuSetup.NewKitButton("CodeSubmitButton", frame, "btn_green", "-", new Vector2(0f, -150f), new Vector2(360f, 80f));
        SetKey(submit.GetComponentInChildren<TMP_Text>(true), "code.submit", table);
        Button close = ChumnProgressMenuSetup.NewCloseButton("CodeCloseButton", frame, new Vector2(354f, 184f));

        CheatCodePanel logic = ChumnUiTheme.GetOrAdd<CheatCodePanel>(panel);
        var so = new SerializedObject(logic);
        so.FindProperty("input").objectReferenceValue = input;
        so.FindProperty("slotText").objectReferenceValue = slot;
        so.FindProperty("resultText").objectReferenceValue = result;
        so.FindProperty("submitButton").objectReferenceValue = submit;
        so.FindProperty("closeButton").objectReferenceValue = close;
        ChumnProgressMenuSetup.SetArray(so.FindProperty("chapters"), chapters);
        ChumnProgressMenuSetup.SetArray(so.FindProperty("skins"), skins);
        so.FindProperty("menu").objectReferenceValue = menu;
        so.ApplyModifiedPropertiesWithoutUndo();

        ChumnProgressMenuSetup.WireTransition(panel, frame, backdrop);
        panel.SetActive(false);
        return panel;
    }

    private static TMP_InputField BuildInput(Transform frame, LocTable table)
    {
        Image box = ChumnProgressMenuSetup.NewImage("CodeInput", frame, CodeFieldSize, new Vector2(0f, 35f));
        ChumnUiTheme.ApplyKit(box, "btn_dark");
        ChumnUiTheme.FitBorder(box);
        box.raycastTarget = true;

        RectTransform area = ChumnProgressMenuSetup.NewRect("TextArea", box.transform, Vector2.zero, Vector2.zero);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(30f, 8f);
        area.offsetMax = new Vector2(-30f, -8f);
        area.gameObject.AddComponent<RectMask2D>();

        TMP_Text placeholder = Stretch(ChumnProgressMenuSetup.NewText("Placeholder", area, "-", Vector2.zero, Vector2.zero, UiPalette.BodySize, false, UiPalette.TextMuted));
        SetKey(placeholder, "code.placeholder", table);
        TMP_Text text = Stretch(ChumnProgressMenuSetup.NewText("Text", area, "", Vector2.zero, Vector2.zero, UiPalette.BodySize, true, UiPalette.Text));

        TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = box;
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.fontAsset = text.font;
        input.pointSize = UiPalette.BodySize;
        input.characterLimit = 24;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.customCaretColor = true;
        input.caretColor = UiPalette.Text;
        input.caretWidth = 3;
        input.navigation = new Navigation { mode = Navigation.Mode.None };
        return input;
    }

    private static TMP_Text Stretch(TMP_Text text)
    {
        RectTransform rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return text;
    }

    private static void SetKey(TMP_Text text, string key, LocTable table)
    {
        text.text = Loc.Resolve(table, key, GameLanguage.English);
        var so = new SerializedObject(text.gameObject.AddComponent<LocalizedText>());
        so.FindProperty("key").stringValue = key;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
