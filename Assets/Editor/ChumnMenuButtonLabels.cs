using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ChumnMenuButtonLabels
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string TablePath = "Assets/Resources/Localization/strings.txt";
    private const string LabelName = "Label";
    private const float StyleSize = 28f;
    private const string MenuOutlineSuffix = "Menu Outline";
    private const float FitMargin = 0.94f;

    [MenuItem("Tools/Chumn Language/Menu Button Labels")]
    private static void Menu()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Language] Thoát Play Mode rồi chạy lại.");
            return false;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        LocTable table = LocTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath).text);
        string previous = SceneManager.GetActiveScene().path;
        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        Button[] buttons = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true)).ToArray();

        var labels = new Dictionary<string, TMP_Text>();
        foreach (string name in MenuButtonLayout.Buttons)
        {
            Button button = buttons.FirstOrDefault(b => b.name == name);
            if (button == null)
            {
                Debug.LogWarning("[Chumn Language] MainMenu thiếu nút " + name + " → bỏ qua.");
                continue;
            }

            Image image = button.GetComponent<Image>();

            float scale = name == "PlayButton" ? MenuButtonLayout.PlayScale : 1f;
            var rt = (RectTransform)button.transform;
            rt.sizeDelta = MenuButtonLayout.ButtonSize * scale;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, MenuButtonLayout.GetY(name));
            EditorUtility.SetDirty(button.transform);

            ChumnUiTheme.ApplyKit(image, MenuButtonLayout.GetFramePiece(name));
            image.preserveAspect = false;
            ChumnUiTheme.FitBorder(image);

            TMP_Text label = MakeLabel(button, name, table);
            label.fontSize = MenuButtonLayout.LabelFontSize * scale;
            EditorUtility.SetDirty(label);
            labels[name] = label;
        }

        WarnIfOverflow(labels.Values, table);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!string.IsNullOrEmpty(previous) && previous != MainMenuPath && File.Exists(previous))
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

        Debug.Log("[Chumn Language] ✅ 6 nút MainMenu dùng khung viền neon trơn (PLAY btn_cyan, còn lại btn_dark), chữ giữa khung theo ngôn ngữ, cỡ " + MenuButtonLayout.LabelFontSize + " / PLAY ×" + MenuButtonLayout.PlayScale + ".");
        return true;
    }

    private static TMP_Text MakeLabel(Button button, string name, LocTable table)
    {
        foreach (TMP_Text old in button.GetComponentsInChildren<TMP_Text>(true))
            Object.DestroyImmediate(old.gameObject);

        var go = new GameObject(LabelName, typeof(RectTransform));
        go.layer = button.gameObject.layer;
        go.transform.SetParent(button.transform, false);

        var rt = (RectTransform)go.transform;
        Rect area = MenuButtonLayout.GetSharedLabelArea();
        rt.anchorMin = area.min;
        rt.anchorMax = area.max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        string key = MenuButtonLayout.GetKey(name);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = Loc.Resolve(table, key, GameLanguage.English);
        ChumnUiTheme.StyleText(text, StyleSize, true, UiPalette.Text, true);
        if (text.font != null)
            text.fontSharedMaterial = ChumnUiTheme.GetTextMaterial(text.font, MenuOutlineSuffix, UiPalette.TextOutline, UiPalette.OutlineWidth, MenuButtonLayout.LabelFaceDilate);
        text.alignment = TextAlignmentOptions.Capline;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;

        LocalizedText localized = go.AddComponent<LocalizedText>();
        var so = new SerializedObject(localized);
        so.FindProperty("key").stringValue = key;
        so.ApplyModifiedPropertiesWithoutUndo();
        return text;
    }

    private static void WarnIfOverflow(IEnumerable<TMP_Text> texts, LocTable table)
    {
        Canvas.ForceUpdateCanvases();
        foreach (TMP_Text text in texts)
        {
            string key = text.GetComponent<LocalizedText>().Key;
            Rect box = text.rectTransform.rect;
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                string content = Loc.Resolve(table, key, language);
                Vector2 preferred = text.GetPreferredValues(content);
                if (preferred.x > box.width * FitMargin || preferred.y > box.height)
                    Debug.LogWarning("[Chumn Language] Chữ \"" + content + "\" cỡ " + text.fontSize + " không vừa nút " + text.transform.parent.name
                        + " (" + preferred + " / ô " + box.size + ") → giảm MenuButtonLayout.LabelFontSize.");
            }
        }
    }
}
