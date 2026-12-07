using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ChumnGunSetup
{
    private const string BulletTexturePath = "Assets/Art/VFX/VFX_Bullet.png";
    private const string BulletPrefabPath = "Assets/Prefabs/Weapons/Bullet.prefab";

    private const string FirePointName = "FirePoint";
    private const string GunItemName = "GunItem";

    private static readonly Vector3 FirePointLocal = new Vector3(1.5f, 0f, 0f);
    private static readonly Vector2 GunItemPosition = new Vector2(0f, -280f);
    private static readonly Vector2 ContinueButtonPosition = new Vector2(0f, -360f);

    private const int BulletSortingOrder = 6;

    [MenuItem("Tools/Chumn Gun/Setup Gun")]
    private static void SetupGun()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Gun] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        PlayerAttack playerAttack = Object.FindFirstObjectByType<PlayerAttack>(FindObjectsInactive.Include);
        if (playerAttack == null || playerAttack.weaponDirection == null)
        {
            Debug.LogError("[Chumn Gun] Không tìm thấy Player (PlayerAttack + WeaponDirection). Mở scene Game rồi chạy lại.");
            return;
        }

        UpgradeManager upgradeManager = Object.FindFirstObjectByType<UpgradeManager>(FindObjectsInactive.Include);
        if (upgradeManager == null)
        {
            Debug.LogError("[Chumn Gun] Không tìm thấy UpgradeManager trong scene.");
            return;
        }

        SpriteRenderer playerRenderer = playerAttack.GetComponentInChildren<SpriteRenderer>();
        int sortingLayerId = playerRenderer != null ? playerRenderer.sortingLayerID : 0;

        Bullet bulletPrefab = CreateBulletPrefab(sortingLayerId);
        Transform firePoint = CreateFirePoint(playerAttack.weaponDirection);
        SetupPlayerGun(playerAttack, firePoint, bulletPrefab);
        bool shopOk = SetupShopItem(upgradeManager);

        EditorSceneManager.MarkSceneDirty(playerAttack.gameObject.scene);
        EditorSceneManager.SaveScene(playerAttack.gameObject.scene);

        Debug.Log(shopOk
            ? "[Chumn Gun] ✅ Xong! Đã tạo Bullet prefab, FirePoint, PlayerGun và nút GUN trong Shop. Scene đã lưu."
            : "[Chumn Gun] ⚠️ Súng đã gắn xong nhưng KHÔNG tạo được nút Shop (xem lỗi phía trên).");
    }

    private static Bullet CreateBulletPrefab(int sortingLayerId)
    {
        Sprite sprite = GetOrCreateBulletSprite();

        GameObject temp = new GameObject("Bullet");
        SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = sortingLayerId;
        sr.sortingOrder = BulletSortingOrder;
        temp.AddComponent<Bullet>();

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Weapons")) AssetDatabase.CreateFolder("Assets/Prefabs", "Weapons");

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, BulletPrefabPath);
        Object.DestroyImmediate(temp);

        return prefab.GetComponent<Bullet>();
    }

    private static Sprite GetOrCreateBulletSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder("Assets/Art/VFX")) AssetDatabase.CreateFolder("Assets/Art", "VFX");

        if (!File.Exists(BulletTexturePath))
        {
            File.WriteAllBytes(BulletTexturePath, CreateBulletTexture().EncodeToPNG());
            AssetDatabase.ImportAsset(BulletTexturePath);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(BulletTexturePath);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 32f;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(BulletTexturePath);
    }

    private static Texture2D CreateBulletTexture()
    {
        const int width = 48;
        const int height = 16;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        Color core = new Color(1f, 1f, 0.85f, 1f);
        Color edge = new Color(1f, 0.6f, 0.1f, 1f);
        float radius = height / 2f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, width - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, radius)) / radius;

                float tail = Mathf.Clamp01((x + 0.5f) / (width * 0.6f));

                Color c = Color.Lerp(core, edge, Mathf.Clamp01(d * 1.4f));
                c.a = Mathf.Clamp01((1f - d) * 3f) * tail;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        return tex;
    }

    private static Transform CreateFirePoint(Transform weaponDirection)
    {
        Transform old = weaponDirection.Find(FirePointName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject firePoint = new GameObject(FirePointName);
        firePoint.transform.SetParent(weaponDirection, false);
        firePoint.transform.localPosition = FirePointLocal;
        Undo.RegisterCreatedObjectUndo(firePoint, "Create FirePoint");

        return firePoint.transform;
    }

    private static void SetupPlayerGun(PlayerAttack playerAttack, Transform firePoint, Bullet bulletPrefab)
    {
        PlayerGun gun = playerAttack.GetComponent<PlayerGun>();
        if (gun == null) gun = Undo.AddComponent<PlayerGun>(playerAttack.gameObject);

        int meteorMask = playerAttack.meteorLayer.value != 0
            ? playerAttack.meteorLayer.value
            : LayerMask.GetMask("Meteor");

        var so = new SerializedObject(gun);
        so.FindProperty("firePoint").objectReferenceValue = firePoint;
        so.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
        so.FindProperty("meteorLayer").intValue = meteorMask;
        so.ApplyModifiedProperties();
    }

    private static bool SetupShopItem(UpgradeManager upgradeManager)
    {
        ShopUpgradeUI template = null;
        foreach (ShopUpgradeUI ui in Object.FindObjectsByType<ShopUpgradeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ui.gameObject.name == GunItemName) continue;

            var so = new SerializedObject(ui);
            if (so.FindProperty("upgradeType").enumValueIndex == (int)ShopUpgradeUI.UpgradeType.MoveSpeed)
            {
                template = ui;
                break;
            }
        }

        if (template == null)
        {
            Debug.LogError("[Chumn Gun] Không tìm thấy MoveSpeedItem (ShopUpgradeUI) trong ShopPanel.");
            return false;
        }

        Transform shopPanel = template.transform.parent;

        Transform oldItem = shopPanel.Find(GunItemName);
        if (oldItem != null) Undo.DestroyObjectImmediate(oldItem.gameObject);

        GameObject gunItem = Object.Instantiate(template.gameObject, shopPanel);
        gunItem.name = GunItemName;
        Undo.RegisterCreatedObjectUndo(gunItem, "Create GunItem");

        ((RectTransform)gunItem.transform).anchoredPosition = GunItemPosition;

        ShopUpgradeUI gunUI = gunItem.GetComponent<ShopUpgradeUI>();
        var gunSo = new SerializedObject(gunUI);
        gunSo.FindProperty("upgradeType").enumValueIndex = (int)ShopUpgradeUI.UpgradeType.Gun;
        gunSo.ApplyModifiedProperties();

        Transform nameText = gunItem.transform.Find("NameText");
        if (nameText != null && nameText.TryGetComponent(out TMP_Text nameTmp))
        {
            nameTmp.text = "GUN";
        }

        Button button = gunItem.GetComponentInChildren<Button>(true);
        if (button != null)
        {
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, i);
            }
            UnityEventTools.AddPersistentListener(button.onClick, upgradeManager.BuyGun);

            TMP_Text buttonText = button.GetComponentInChildren<TMP_Text>(true);
            if (buttonText != null) buttonText.text = "BUY";
        }

        Transform continueButton = shopPanel.Find("ContinueButton");
        if (continueButton != null)
        {
            Undo.RecordObject(continueButton, "Move ContinueButton");
            ((RectTransform)continueButton).anchoredPosition = ContinueButtonPosition;
        }

        return true;
    }
}
