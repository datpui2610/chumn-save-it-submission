using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChumnFeedbackSetup
{
    private const string PlanetVisualName = "AirplaneVisual";

    [MenuItem("Tools/Chumn Feedback/Setup Planet Feedback")]
    private static void SetupPlanetFeedback()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Feedback] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        PlanetHealth planet = Object.FindFirstObjectByType<PlanetHealth>(FindObjectsInactive.Include);
        if (planet == null)
        {
            Debug.LogError("[Chumn Feedback] Không tìm thấy PlanetHealth. Mở scene Game rồi chạy lại.");
            return;
        }

        SpriteRenderer planetRenderer = FindChildRenderer(planet.transform, PlanetVisualName);
        if (planetRenderer == null)
        {
            Debug.LogError("[Chumn Feedback] Không tìm thấy SpriteRenderer của AirplaneVisual bên trong " + planet.name + ".");
            return;
        }

        PlanetDamageFeedback feedback = planet.GetComponent<PlanetDamageFeedback>();
        if (feedback == null) feedback = Undo.AddComponent<PlanetDamageFeedback>(planet.gameObject);

        var so = new SerializedObject(feedback);
        so.FindProperty("planetHealth").objectReferenceValue = planet;
        so.FindProperty("planetRenderer").objectReferenceValue = planetRenderer;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(planet.gameObject.scene);
        EditorSceneManager.SaveScene(planet.gameObject.scene);
        Selection.activeGameObject = planet.gameObject;

        Debug.Log("[Chumn Feedback] ✅ Đã gắn PlanetDamageFeedback vào " + planet.name + " và lưu scene.");
    }

    private static SpriteRenderer FindChildRenderer(Transform root, string childName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == childName && t.TryGetComponent(out SpriteRenderer sr))
                return sr;
        }

        return null;
    }
}
