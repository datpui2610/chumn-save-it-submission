using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnShopSetup
{
    private const string PlanetRepairItemName = "PlanetRepairItem";

    [MenuItem("Tools/Chumn Shop/Setup Planet Repair Button")]
    private static void SetupPlanetRepairButton()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Shop] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        GameObject item = null;
        foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rt.name == PlanetRepairItemName)
            {
                item = rt.gameObject;
                break;
            }
        }

        if (item == null)
        {
            Debug.LogError("[Chumn Shop] Không tìm thấy PlanetRepairItem. Mở scene Game rồi chạy lại.");
            return;
        }

        ShopUpgradeUI ui = item.GetComponent<ShopUpgradeUI>();
        if (ui == null) ui = Undo.AddComponent<ShopUpgradeUI>(item);

        Transform priceText = item.transform.Find("PriceText");
        Transform levelText = item.transform.Find("LevelText");
        Button button = item.GetComponentInChildren<Button>(true);

        var so = new SerializedObject(ui);
        so.FindProperty("upgradeType").enumValueIndex = (int)ShopUpgradeUI.UpgradeType.PlanetRepair;
        so.FindProperty("priceText").objectReferenceValue = priceText != null ? priceText.GetComponent<TMP_Text>() : null;
        so.FindProperty("levelText").objectReferenceValue = levelText != null ? levelText.GetComponent<TMP_Text>() : null;
        so.FindProperty("upgradeButton").objectReferenceValue = button;
        so.ApplyModifiedProperties();

        if (priceText == null || button == null)
        {
            Debug.LogWarning("[Chumn Shop] Thiếu PriceText hoặc Button trong PlanetRepairItem - kiểm tra lại Inspector.");
        }

        EditorSceneManager.MarkSceneDirty(item.scene);
        EditorSceneManager.SaveScene(item.scene);
        Selection.activeGameObject = item;

        Debug.Log("[Chumn Shop] ✅ Đã gắn ShopUpgradeUI (PlanetRepair) vào PlanetRepairItem và lưu scene.");
    }
}
