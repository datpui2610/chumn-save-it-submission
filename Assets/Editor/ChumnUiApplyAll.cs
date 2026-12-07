using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChumnUiApplyAll
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";

    [MenuItem("Tools/Chumn UI/Apply All UI Style")]
    private static void ApplyAll()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!ChumnUiKit.Import())
            return;

        ChumnAppIcon.Apply();

        EditorSceneManager.OpenScene(GameScenePath);

        if (!ChumnShopTabsSetup.Run())
            return;

        if (!ChumnHudStyle.Run())
            return;

        if (!ChumnChapterSetup.Run())
            return;

        if (!ChumnOverlayStyle.RunGame())
            return;

        if (!ChumnAudioSetup.Run())
            return;

        if (!ChumnMenuStyle.Run())
            return;

        if (!ChumnProgressMenuSetup.Run())
            return;

        if (!ChumnMenuButtonLabels.Run())
            return;

        if (!ChumnIntroSetup.Run())
            return;

        if (!ChumnLocalizationSetup.Run())
            return;

        Debug.Log("[Chumn UI] ✅ Apply All UI Style xong.");
    }
}
