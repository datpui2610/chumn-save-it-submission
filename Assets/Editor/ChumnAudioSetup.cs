using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ChumnAudioSetup
{
    private const string Folder = "Assets/Audio/SFX";
    private const string ExplosionPath = Folder + "/MeteorDestroy.wav";
    private const string PurchasePath = Folder + "/Purchase.wav";
    private const string ShieldPath = Folder + "/ShieldOn.wav";
    private const string BombPath = Folder + "/BombBlast.wav";
    private const string SlowTimePath = Folder + "/SlowTime.wav";
    private const string DroneShotPath = Folder + "/DroneShot.wav";
    private const string MissilePath = Folder + "/MissileLaunch.wav";
    private const string PickupPath = Folder + "/Pickup.wav";

    private static readonly string[] MeteorPrefabs =
    {
        "Assets/Prefabs/Meteors/Meteor.prefab", "Assets/Prefabs/Meteors/MeteorSmall.prefab", "Assets/Prefabs/Meteors/MeteorBig.prefab", "Assets/Prefabs/Meteors/MeteorBoss.prefab"
    };

    [MenuItem("Tools/Chumn UI/Setup Missing SFX")]
    private static void SetupMenu()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn UI] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        UpgradeManager upgrades = Object.FindFirstObjectByType<UpgradeManager>(FindObjectsInactive.Include);
        ShieldSkill shield = Object.FindFirstObjectByType<ShieldSkill>(FindObjectsInactive.Include);
        BombSkill bomb = Object.FindFirstObjectByType<BombSkill>(FindObjectsInactive.Include);
        SlowTimeSkill slow = Object.FindFirstObjectByType<SlowTimeSkill>(FindObjectsInactive.Include);
        DroneSkill drone = Object.FindFirstObjectByType<DroneSkill>(FindObjectsInactive.Include);
        MissileSkill missile = Object.FindFirstObjectByType<MissileSkill>(FindObjectsInactive.Include);
        if (upgrades == null || shield == null || bomb == null || slow == null || drone == null || missile == null)
        {
            Debug.LogError("[Chumn UI] Không tìm thấy UpgradeManager hoặc kỹ năng trong Shop. Mở scene Game rồi chạy lại.");
            return false;
        }

        AudioClip explosion = GetOrCreate(ExplosionPath, SfxSynth.CreateExplosion());
        AudioClip purchase = GetOrCreate(PurchasePath, SfxSynth.CreatePurchase());
        AudioClip shieldOn = GetOrCreate(ShieldPath, SfxSynth.CreateShield());
        AudioClip bombBlast = GetOrCreate(BombPath, SfxSynth.CreateBomb());
        AudioClip slowTime = GetOrCreate(SlowTimePath, SfxSynth.CreateSlowTime());
        AudioClip droneShot = GetOrCreate(DroneShotPath, SfxSynth.CreateDroneShot());
        AudioClip missileLaunch = GetOrCreate(MissilePath, SfxSynth.CreateMissile());
        AudioClip pickup = GetOrCreate(PickupPath, SfxSynth.CreatePickup());

        foreach (string path in MeteorPrefabs)
            AssignToPrefab(path, explosion);

        AssignIfEmpty(upgrades, "purchaseSFX", purchase);
        AssignIfEmpty(shield, "activateSFX", shieldOn);
        AssignIfEmpty(bomb, "activateSFX", bombBlast);
        AssignIfEmpty(slow, "activateSFX", slowTime);
        AssignIfEmpty(drone, "shootSFX", droneShot);
        AssignIfEmpty(missile, "launchSFX", missileLaunch);

        ItemDropper dropper = Object.FindFirstObjectByType<ItemDropper>(FindObjectsInactive.Include);
        if (dropper != null)
            AssignIfEmpty(dropper, "pickupSFX", pickup);
        else
            Debug.LogWarning("[Chumn UI] Chưa có ItemDropper (chạy Tools > Chumn Shop > Setup Shop Tabs trước) → chưa gán âm nhặt đồ.");

        EditorSceneManager.MarkSceneDirty(upgrades.gameObject.scene);
        EditorSceneManager.SaveScene(upgrades.gameObject.scene);

        Debug.Log("[Chumn UI] ✅ Xong! Âm phá meteor, mua đồ, Khiên, Bom, Làm chậm, Drone, Tên lửa, nhặt đồ đã có. Scene + prefab đã lưu.");
        return true;
    }

    private static AudioClip GetOrCreate(string path, float[] samples)
    {
        if (!File.Exists(path))
        {
            File.WriteAllBytes(path, SfxSynth.EncodeWav(samples));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static void AssignToPrefab(string path, AudioClip clip)
    {
        using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
        {
            MeteorHealth health = scope.prefabContentsRoot.GetComponentInChildren<MeteorHealth>(true);
            if (health == null)
            {
                Debug.LogWarning("[Chumn UI] " + path + " không có MeteorHealth → bỏ qua.");
                return;
            }

            AssignIfEmpty(health, "destroySFX", clip);
        }
    }

    private static void AssignIfEmpty(Object target, string field, AudioClip clip)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property.objectReferenceValue == null)
        {
            property.objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
