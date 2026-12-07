using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnBossSetup
{
    private const string SourcePrefabPath = "Assets/Prefabs/Meteors/MeteorBig.prefab";
    private const string BossPrefabPath = "Assets/Prefabs/Meteors/MeteorBoss.prefab";
    private const float BossScaleMultiplier = 2f;

    private const string HPBackgroundName = "HPBackground";
    private const string BarName = "BossHPBackground";

    private static readonly Vector2 BarPosition = new Vector2(0f, -187f);
    private static readonly Vector2 BarSize = new Vector2(600f, 50f);
    private static readonly Color BarFillColor = new Color(1f, 0.2f, 0.45f, 1f);

    [MenuItem("Tools/Chumn Boss/Setup Boss")]
    private static void SetupBoss()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Boss] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        PlanetHealthUI planetHealthUI = Object.FindFirstObjectByType<PlanetHealthUI>(FindObjectsInactive.Include);
        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>(FindObjectsInactive.Include);
        if (planetHealthUI == null || spawner == null)
        {
            Debug.LogError("[Chumn Boss] Không tìm thấy Canvas (PlanetHealthUI) hoặc MeteorSpawner. Mở scene Game rồi chạy lại.");
            return;
        }

        Transform canvas = planetHealthUI.transform;
        Transform hpBackground = canvas.Find(HPBackgroundName);
        if (hpBackground == null)
        {
            Debug.LogError("[Chumn Boss] Không tìm thấy Canvas > HPBackground (thanh HP Planet) để nhân bản.");
            return;
        }

        GameObject bossPrefab = CreateBossPrefab();
        if (bossPrefab == null)
            return;

        AssignBossPrefab(spawner, bossPrefab);

        GameObject bar = CreateBossBar(canvas, hpBackground, spawner);
        if (bar == null)
            return;

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);
        Selection.activeGameObject = bar;

        Debug.Log("[Chumn Boss] ✅ Xong! Đã tạo MeteorBoss prefab, gán vào MeteorSpawner, tạo BossHPBackground + BossHealthUI. Scene đã lưu.");
    }

    private static GameObject CreateBossPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath) == null)
        {
            Debug.LogError("[Chumn Boss] Không tìm thấy " + SourcePrefabPath);
            return null;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(SourcePrefabPath);
        try
        {
            MeteorType meteorType = root.GetComponent<MeteorType>();
            if (meteorType == null)
            {
                Debug.LogError("[Chumn Boss] MeteorBig không có MeteorType.");
                return null;
            }

            root.name = "MeteorBoss";
            meteorType.meteorType = MeteorType.Type.Boss;

            Vector3 scale = root.transform.localScale;
            root.transform.localScale = new Vector3(scale.x * BossScaleMultiplier, scale.y * BossScaleMultiplier, scale.z);

            return PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void AssignBossPrefab(MeteorSpawner spawner, GameObject bossPrefab)
    {
        var so = new SerializedObject(spawner);
        so.FindProperty("bossMeteorPrefab").objectReferenceValue = bossPrefab;
        so.ApplyModifiedProperties();
    }

    private static GameObject CreateBossBar(Transform canvas, Transform hpBackground, MeteorSpawner spawner)
    {
        Transform old = canvas.Find(BarName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject bar = Object.Instantiate(hpBackground.gameObject, canvas);
        bar.name = BarName;
        Undo.RegisterCreatedObjectUndo(bar, "Create BossHPBackground");

        bar.transform.SetSiblingIndex(hpBackground.GetSiblingIndex() + 1);

        Transform fill = bar.transform.Find("HPFill");
        Transform text = bar.transform.Find("HPText");
        Image fillImage = fill != null ? fill.GetComponent<Image>() : null;
        TMP_Text hpText = text != null ? text.GetComponent<TMP_Text>() : null;
        if (fillImage == null || hpText == null)
        {
            Debug.LogError("[Chumn Boss] HPBackground thiếu HPFill (Image) hoặc HPText (TMP_Text).");
            Undo.DestroyObjectImmediate(bar);
            return null;
        }

        fill.name = "BossHPFill";
        text.name = "BossHPText";

        RectTransform barRect = (RectTransform)bar.transform;
        barRect.anchorMin = new Vector2(0.5f, 1f);
        barRect.anchorMax = new Vector2(0.5f, 1f);
        barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.anchoredPosition = BarPosition;
        barRect.sizeDelta = BarSize;

        StretchToParent((RectTransform)fill);
        StretchToParent((RectTransform)text);

        fillImage.color = BarFillColor;
        hpText.text = "BOSS";

        BossHealthUI ui = canvas.GetComponent<BossHealthUI>();
        if (ui == null) ui = Undo.AddComponent<BossHealthUI>(canvas.gameObject);

        var so = new SerializedObject(ui);
        so.FindProperty("meteorSpawner").objectReferenceValue = spawner;
        so.FindProperty("barRoot").objectReferenceValue = bar;
        so.FindProperty("hpFill").objectReferenceValue = fillImage;
        so.FindProperty("hpText").objectReferenceValue = hpText;
        so.ApplyModifiedProperties();

        return bar;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
