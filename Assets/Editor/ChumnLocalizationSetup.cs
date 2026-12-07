using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChumnLocalizationSetup
{
    private const string TablePath = "Assets/Resources/Localization/strings.txt";
    private static readonly string[] ScenePaths = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Game.unity", "Assets/Scenes/Intro.unity" };

    [MenuItem("Tools/Chumn Language/Apply Text Keys")]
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

        TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath);
        if (asset == null)
        {
            Debug.LogError("[Chumn Language] Thiếu " + TablePath);
            return false;
        }

        LocTable table = LocTable.Parse(asset.text);
        string previous = SceneManager.GetActiveScene().path;
        var report = new List<string>();

        GameObject root = PrefabUtility.LoadPrefabContents(ChumnOverlayStyle.SettingsPrefabPath);
        try
        {
            report.Add("SettingsPanel " + Apply(root.GetComponentsInChildren<TMP_Text>(true), root.GetComponentsInChildren<MonoBehaviour>(true), table));
            PrefabUtility.SaveAsPrefabAsset(root, ChumnOverlayStyle.SettingsPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        foreach (string path in ScenePaths)
        {
            if (!File.Exists(path))
                continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            TMP_Text[] texts = roots.SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true)).ToArray();
            MonoBehaviour[] behaviours = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();

            report.Add(Path.GetFileNameWithoutExtension(path) + " " + Apply(texts, behaviours, table));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!string.IsNullOrEmpty(previous) && File.Exists(previous))
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

        Debug.Log("[Chumn Language] ✅ Đã gắn mã dịch (số chữ): " + string.Join(", ", report) + ".");
        return true;
    }

    private static int Apply(TMP_Text[] texts, MonoBehaviour[] behaviours, LocTable table)
    {
        HashSet<TMP_Text> codeDriven = LocTextScan.FindCodeDrivenTexts(behaviours);
        int count = 0;

        foreach (TMP_Text text in texts)
        {
            LocalizedText existing = text.GetComponent<LocalizedText>();

            string key = null;
            if (!codeDriven.Contains(text))
                key = existing != null && table.Keys.Contains(existing.Key) ? existing.Key : LocTextScan.FindKey(table, text.text);

            if (key == null)
            {
                if (existing != null && !PrefabUtility.IsPartOfPrefabInstance(existing))
                    Object.DestroyImmediate(existing, true);
                continue;
            }

            if (existing == null)
                existing = text.gameObject.AddComponent<LocalizedText>();

            var so = new SerializedObject(existing);
            so.FindProperty("key").stringValue = key;
            so.ApplyModifiedPropertiesWithoutUndo();
            count++;
        }

        return count;
    }
}
