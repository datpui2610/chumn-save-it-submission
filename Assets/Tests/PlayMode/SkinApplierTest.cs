using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SkinApplierTest
{
    [SetUp]
    public void SetUp() { GameSave.ClearAll(); }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        Time.timeScale = 1f;
    }

    private static SkinData[] Defaults()
    {
        return SkinSettings.CreateDefaults().Select(SkinData.Create).ToArray();
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    private static SkinApplier NewApplier()
    {
        GameObject host = new GameObject("TestSkinApplier");
        SkinApplier applier = host.AddComponent<SkinApplier>();
        applier.Configure(Defaults());
        return applier;
    }

    [UnityTest]
    public IEnumerator DefaultSkins_KeepOriginalMaterials()
    {
        yield return LoadGame();
        SpriteRenderer chumn = Object.FindAnyObjectByType<PlayerMovement>().playerVisual;
        Material before = chumn.sharedMaterial;

        NewApplier().Apply();

        Assert.AreSame(before, chumn.sharedMaterial, "Skin mặc định không đổi material");
    }

    [UnityTest]
    public IEnumerator EquippedSkins_UseHueShiftMaterial()
    {
        yield return LoadGame();
        SpriteRenderer chumn = Object.FindAnyObjectByType<PlayerMovement>().playerVisual;
        SpriteRenderer ship = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>();
        Material shipBefore = ship.sharedMaterial;

        SkinSettings[] all = SkinSettings.CreateDefaults();
        StarWallet.Add(100);
        SkinSettings ember = all.First(s => s.skinId == "chumn_ember");
        Assert.IsTrue(SkinManager.Buy(ember));
        Assert.IsTrue(SkinManager.Equip(ember));

        NewApplier().Apply();

        Assert.AreEqual(SkinMaterials.ShaderName, chumn.sharedMaterial.shader.name, "Chumn dùng shader skin");
        Assert.AreSame(shipBefore, ship.sharedMaterial, "Phi thuyền chưa đổi skin → giữ material gốc");

        chumn.color = Color.red;
        Assert.AreEqual(SkinMaterials.ShaderName, chumn.sharedMaterial.shader.name);
        chumn.color = Color.white;
    }

    [UnityTest]
    public IEnumerator ShipSkin_AppliesToAirplane()
    {
        yield return LoadGame();
        SpriteRenderer ship = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>();

        SkinSettings gold = SkinSettings.CreateDefaults().First(s => s.skinId == "ship_gold");
        StarWallet.Add(300);
        SkinManager.Buy(gold);
        SkinManager.Equip(gold);

        NewApplier().Apply();

        Assert.AreEqual(SkinMaterials.ShaderName, ship.sharedMaterial.shader.name);
    }

    private static SkinApplier NewApplierWithArt(string skinId, System.Action<SkinSettings> setArt)
    {
        SkinSettings[] all = SkinSettings.CreateDefaults();
        SkinSettings skin = all.First(s => s.skinId == skinId);
        setArt(skin);

        StarWallet.Add(skin.price);
        Assert.IsTrue(SkinManager.Buy(skin));
        Assert.IsTrue(SkinManager.Equip(skin));

        SkinApplier applier = new GameObject("TestSkinApplier").AddComponent<SkinApplier>();
        applier.Configure(all.Select(SkinData.Create).ToArray());
        return applier;
    }

    [UnityTest]
    public IEnumerator ChumnArtSkin_SwapsController()
    {
        yield return LoadGame();
        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        Animator animator = player.playerAnimator;
        Material before = player.playerVisual.sharedMaterial;
        var controller = new AnimatorOverrideController(animator.runtimeAnimatorController);

        SkinApplier applier = NewApplierWithArt("chumn_ember", s => s.chumnController = controller);
        applier.Apply();

        Assert.AreSame(controller, animator.runtimeAnimatorController, "Chumn dùng bộ động tác của skin");
        Assert.AreSame(controller, applier.LastChumnController);
        Assert.AreSame(before, player.playerVisual.sharedMaterial, "Skin có ảnh giữ material gốc, không đổi màu");

        yield return null;
        Assert.IsTrue(animator.isActiveAndEnabled, "Animator vẫn chạy với controller skin");
    }

    [UnityTest]
    public IEnumerator ShipArtSkin_SwapsSprite_ShieldStillHugs()
    {
        yield return LoadGame();
        SpriteRenderer ship = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>();
        Sprite original = ship.sprite;
        Material before = ship.sharedMaterial;
        Vector2 pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
        Sprite copy = Sprite.Create(original.texture, original.rect, pivot, original.pixelsPerUnit, 0, SpriteMeshType.Tight);

        SkinApplier applier = NewApplierWithArt("ship_ember", s => s.shipSprite = copy);
        applier.Apply();

        Assert.AreSame(copy, ship.sprite, "Phi thuyền dùng ảnh skin");
        Assert.AreSame(copy, applier.LastShipSprite);
        Assert.AreSame(before, ship.sharedMaterial, "Skin có ảnh giữ material gốc, không đổi màu");

        ShieldSkill shield = Object.FindAnyObjectByType<ShieldSkill>(FindObjectsInactive.Include);
        Assert.IsNotNull(shield, "Scene thiếu ShieldSkill");
        Vector2 aboveFuselage = new Vector2(0f, Object.FindAnyObjectByType<MeteorSpawner>().ImpactY + 0.5f);
        Assert.IsTrue(shield.Contains(aboveFuselage, 0f), "Khiên vẫn ôm thân tàu sau khi đổi ảnh tàu");
    }
}
