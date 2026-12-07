using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChumnGunVisualSetup
{
    public const string GunSpritePath = "Assets/Art/Items/gun_world.png";
    public const string RifleSpritePath = "Assets/Art/Items/gun_rifle_world.png";
    public const string MachineGunSpritePath = "Assets/Art/Items/gun_machine_world.png";
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string GunObjectName = "GunVisual";
    private const int GunSortingOrder = 11;

    [MenuItem("Tools/Chumn Gun/Setup Gun Visual")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Gun] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        if (SceneManager.GetActiveScene().path != GameScenePath)
        {
            Debug.LogWarning("[Chumn Gun] Mở scene Game rồi chạy lại.");
            return;
        }

        PlayerGun gun = Object.FindAnyObjectByType<PlayerGun>(FindObjectsInactive.Include);
        PlayerMovement movement = gun != null ? gun.GetComponent<PlayerMovement>() : null;
        if (movement == null || movement.playerVisual == null)
        {
            Debug.LogError("[Chumn Gun] Không tìm thấy Player (PlayerGun + PlayerMovement.playerVisual).");
            return;
        }

        Sprite sprite = WriteGunSprite();
        Sprite rifle = WriteSprite(RifleSpritePath, GunArt.RifleWidth, GunArt.RifleHeight, GunArt.PaintRifle(), GunArt.RiflePivotNormalized);
        Sprite machineGun = WriteSprite(MachineGunSpritePath, GunArt.MachineGunWidth, GunArt.MachineGunHeight, GunArt.PaintMachineGun(), GunArt.MachineGunPivotNormalized);
        if (sprite == null)
        {
            Debug.LogError("[Chumn Gun] Không ghi được " + GunSpritePath);
            return;
        }

        Transform old = gun.transform.Find(GunObjectName);
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        var go = new GameObject(GunObjectName);
        go.transform.SetParent(gun.transform, false);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = GunSortingOrder;
        renderer.enabled = false;

        var visual = go.AddComponent<GunVisual>();
        var visualSo = new SerializedObject(visual);
        visualSo.FindProperty("playerVisual").objectReferenceValue = movement.playerVisual;
        visualSo.FindProperty("playerAttack").objectReferenceValue = gun.GetComponent<PlayerAttack>();
        visualSo.FindProperty("rifleSprite").objectReferenceValue = rifle;
        visualSo.FindProperty("machineGunSprite").objectReferenceValue = machineGun;
        visualSo.ApplyModifiedPropertiesWithoutUndo();

        var gunSo = new SerializedObject(gun);
        gunSo.FindProperty("gunVisual").objectReferenceValue = visual;
        gunSo.ApplyModifiedPropertiesWithoutUndo();

        Scene scene = gun.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[Chumn Gun] ✅ Xong! Súng " + GunArt.Width + " × " + GunArt.Height + " ô gắn vào Player (Sorting " + GunSortingOrder + "). Scene Game đã lưu.");
    }

    private static Sprite WriteGunSprite()
    {
        return WriteSprite(GunSpritePath, GunArt.Width, GunArt.Height, GunArt.Paint(), GunArt.PivotNormalized);
    }

    private static Sprite WriteSprite(string path, int width, int height, Color32[] pixels, Vector2 pivot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 1f / PixelWorld.CellSize;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
