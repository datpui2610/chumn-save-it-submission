using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

[DefaultExecutionOrder(10000)]
public class LateAimPress : MonoBehaviour
{
    public Vector2 Target;
    public bool Pressed { get; private set; }

    private void LateUpdate()
    {
        if (Pressed)
            return;

        GunAim.SetOverride(Target, true);
        Pressed = true;
    }
}

public class GunVisualTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn Gun > Setup Gun Visual";

    private bool hadBestWave;
    private int savedBestWave;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
    }

    [TearDown]
    public void TearDown()
    {
        GunAim.ClearOverride();
        Time.timeScale = 1f;

        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    private static GunVisual Gun
    {
        get
        {
            GunVisual gun = Object.FindAnyObjectByType<GunVisual>(FindObjectsInactive.Include);
            Assert.IsNotNull(gun, "Chưa có súng trong scene" + SetupHint);
            return gun;
        }
    }

    private static SpriteRenderer GunRenderer => Gun.GetComponent<SpriteRenderer>();
    private static PlayerMovement Movement => Object.FindAnyObjectByType<PlayerMovement>();
    private static SpriteRenderer Visual => Movement.playerVisual;

    private static void BuyGun()
    {
        CoinManager.Instance.AddCoins(1000);
        UpgradeManager.Instance.BuyGun();
        Assert.IsTrue(UpgradeManager.Instance.HasGun, "Mua súng");
    }

    private static Vector2 TargetUpLeft => (Vector2)Movement.transform.position + new Vector2(-6f, 3f);

    [UnityTest]
    public IEnumerator NoGun_Hidden_BuyShowsGun()
    {
        yield return LoadGame();
        Assert.IsFalse(GunRenderer.enabled, "Chưa mua súng thì không thấy súng");

        BuyGun();
        yield return null;

        Assert.IsTrue(GunRenderer.enabled, "Mua xong thấy súng ngay");
        Assert.AreEqual(11, GunRenderer.sortingOrder, "Súng vẽ trên nhân vật (10)");
        Assert.AreEqual("gun_world", GunRenderer.sprite.name);

        Vector3 muzzle = Gun.transform.TransformPoint(GunArt.MuzzleOffsetCells * PixelWorld.CellSize);
        Assert.Greater(muzzle.x, Visual.bounds.max.x, "Đầu nòng ngoài thân Chumn");
    }

    [UnityTest]
    public IEnumerator AutoAim_BulletFliesTowardMeteor()
    {
        yield return LoadGame();
        BuyGun();
        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        Vector3 player = Gun.transform.parent.position;
        GameObject meteor = Object.Instantiate(spawner.normalMeteorPrefab, player + new Vector3(-8f, 10f, 0f), Quaternion.identity);
        meteor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        meteor.GetComponent<Rigidbody2D>().gravityScale = 0f;
        yield return null;

        GunAim.SetHeldOverride(true);
        float timeout = Time.realtimeSinceStartup + 2f;
        while (Object.FindObjectsByType<Bullet>().Length == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Bullet[] bullets = Object.FindObjectsByType<Bullet>();
        Assert.AreEqual(1, bullets.Length, "Bắn được khi giữ chuột phải");
        Vector2 toMeteor = ((Vector2)meteor.transform.position - (Vector2)bullets[0].transform.position).normalized;
        Assert.Less(Vector2.Angle(bullets[0].Direction, toMeteor), 12f, "Đạn bay về phía thiên thạch (tự nhắm)");
        Assert.IsTrue(Visual.flipX, "Chumn quay mặt về phía thiên thạch (bên trái)");
    }

    [UnityTest]
    public IEnumerator PointerOnBoss_ShootsBoss_PointerAway_ShootsLowest()
    {
        yield return LoadGame();
        BuyGun();
        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        Vector3 player = Gun.transform.parent.position;
        GameObject boss = Still(spawner.BossMeteorPrefab, player + new Vector3(9f, 14f, 0f));
        GameObject low = Still(spawner.normalMeteorPrefab, player + new Vector3(-9f, 7f, 0f));
        yield return null;

        GunAim.SetHeldOverride(true, (Vector2)boss.transform.position);
        yield return WaitForBullet();
        AssertFliesToward(boss, "Trỏ chuột vào Boss thì bắn Boss dù có con khác gần tàu hơn");

        foreach (Bullet bullet in Object.FindObjectsByType<Bullet>())
            Object.Destroy(bullet.gameObject);
        yield return null;

        GunAim.SetHeldOverride(true, (Vector2)player + new Vector2(0f, 25f));
        yield return WaitForBullet();
        AssertFliesToward(low, "Không trỏ vào con nào thì tự nhắm con gần tàu nhất");
    }

    private static GameObject Still(GameObject prefab, Vector3 position)
    {
        GameObject meteor = Object.Instantiate(prefab, position, Quaternion.identity);
        MeteorMovement movement = meteor.GetComponent<MeteorMovement>();
        if (movement != null)
            movement.enabled = false;
        Rigidbody2D body = meteor.GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.zero;
        return meteor;
    }

    private static IEnumerator WaitForBullet()
    {
        float timeout = Time.realtimeSinceStartup + 3f;
        while (Object.FindObjectsByType<Bullet>().Length == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.Greater(Object.FindObjectsByType<Bullet>().Length, 0, "Phải có đạn khi giữ chuột phải");
    }

    private static void AssertFliesToward(GameObject target, string message)
    {
        Bullet bullet = Object.FindObjectsByType<Bullet>()[0];
        Vector2 to = ((Vector2)target.transform.position - (Vector2)bullet.transform.position).normalized;
        Assert.Less(Vector2.Angle(bullet.Direction, to), 12f, message);
    }

    [UnityTest]
    public IEnumerator Magazine_EmptyStopsFire_ReloadsThenFires_HudShows()
    {
        yield return LoadGame();
        AmmoUI ui = Object.FindAnyObjectByType<AmmoUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(ui, "Thiếu ô số đạn — chạy Tools > Chumn UI > Setup Ammo HUD");
        CanvasGroup group = ui.GetComponent<CanvasGroup>();
        TMPro.TMP_Text label = ui.GetComponentInChildren<TMPro.TMP_Text>(true);
        Assert.AreEqual(0f, group.alpha, "Chưa mua súng → ẩn");
        Assert.Less(ui.transform.GetSiblingIndex(), ui.transform.parent.Find("ShopPanel").GetSiblingIndex(), "Nằm dưới Shop");

        BuyGun();
        PlayerGun gun = Object.FindAnyObjectByType<PlayerGun>();
        yield return null;
        Assert.AreEqual(1f, group.alpha);
        Assert.IsTrue(label.isActiveAndEnabled);
        Assert.AreEqual("30 / ∞", label.text);

        for (int i = 0; i < 29; i++)
            gun.Magazine.TryUse();

        GunAim.SetOverride(TargetUpLeft, true);
        float timeout = Time.realtimeSinceStartup + 2f;
        while (!gun.Magazine.IsReloading && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.IsTrue(gun.Magazine.IsReloading, "Bắn viên thứ 30 → nạp đạn");

        yield return null;
        Assert.AreEqual(Loc.Format("hud.reload", 3), label.text);
        label.ForceMeshUpdate();
        Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width, "Chữ vừa ô");

        yield return new WaitForSeconds(2f);
        Assert.AreEqual(0, gun.Magazine.Rounds, "Giữ chuột khi đang nạp vẫn không bắn");
        Time.timeScale = 0f;
        float left = gun.Magazine.ReloadRemaining;
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(left, gun.Magazine.ReloadRemaining, 0.001f, "Pause dừng nạp");
        Time.timeScale = 1f;

        yield return new WaitForSeconds(1.5f);
        Assert.IsFalse(gun.Magazine.IsReloading);
        Assert.Less(gun.Magazine.Rounds, 30, "Nạp xong tự bắn tiếp");
        Assert.Greater(gun.Magazine.Rounds, 20);
    }

    [UnityTest]
    public IEnumerator GunLevel3_RifleOneBullet_Damage2_ThreeAndHalfPerSecond()
    {
        yield return LoadGame();
        CoinManager.Instance.AddCoins(4000);
        UpgradeManager upgrades = UpgradeManager.Instance;
        int start = CoinManager.Instance.CurrentCoins;

        upgrades.BuyGun();
        upgrades.BuyGun();
        upgrades.BuyGun();
        Assert.AreEqual(3, upgrades.GunLevel);
        Assert.AreEqual(start - (400 + 900 + 1400), CoinManager.Instance.CurrentCoins, "Giá 400 / 900 / 1400");
        yield return null;
        yield return null;
        Assert.AreEqual(Gun.RifleSprite, Gun.GetComponent<SpriteRenderer>().sprite, "Cấp 2+ cầm súng trường" + SetupHint);

        LateAimPress press = new GameObject("LateAimPress").AddComponent<LateAimPress>();
        press.Target = TargetUpLeft;
        float timeout = Time.realtimeSinceStartup + 2f;
        while (Object.FindObjectsByType<Bullet>().Length == 0 && Time.realtimeSinceStartup < timeout)
            yield return null;

        Bullet[] first = Object.FindObjectsByType<Bullet>();
        Assert.AreEqual(1, first.Length, "Mỗi lần bắn 1 viên (bỏ đạn chùm)");
        Assert.AreEqual(2, first[0].Damage, "Súng trường 2 sát thương");

        int fired = 0;
        var seen = new System.Collections.Generic.HashSet<Bullet>();
        float until = Time.time + 1f;
        while (Time.time < until)
        {
            foreach (Bullet b in Object.FindObjectsByType<Bullet>())
                if (seen.Add(b)) fired++;
            yield return null;
        }
        Assert.That(fired, Is.InRange(3, 5), "Cấp 3 bắn ~3,5 phát / giây");
    }

    [UnityTest]
    public IEnumerator GunLevel4_MachineGun_Costs2500_Damage3_SevenPerSecond()
    {
        yield return LoadGame();
        UpgradeManager upgrades = UpgradeManager.Instance;
        for (int i = 0; i < 3; i++)
            upgrades.TryGrantFreeLevel(ShopUpgradeUI.UpgradeType.Gun);

        CoinManager.Instance.AddCoins(2499 - CoinManager.Instance.CurrentCoins);
        upgrades.BuyGun();
        Assert.AreEqual(3, upgrades.GunLevel, "Thiếu 1 xu thì chưa mua được");
        CoinManager.Instance.AddCoins(2501);
        upgrades.BuyGun();
        Assert.AreEqual(4, upgrades.GunLevel);
        Assert.AreEqual(2500, CoinManager.Instance.CurrentCoins, "Súng máy 2500 xu");
        upgrades.BuyGun();
        Assert.AreEqual(4, upgrades.GunLevel, "Đủ cấp thì không lên nữa");
        Assert.AreEqual(2500, CoinManager.Instance.CurrentCoins, "Đủ cấp thì không trừ xu");

        yield return null;
        yield return null;
        Assert.IsNotNull(Gun.MachineGunSprite, "Chưa gán hình súng máy" + SetupHint);
        Assert.AreEqual(Gun.MachineGunSprite, Gun.GetComponent<SpriteRenderer>().sprite, "Cấp 4 cầm súng máy");
        Assert.AreEqual("60 / ∞", Object.FindAnyObjectByType<AmmoUI>().GetComponentInChildren<TMPro.TMP_Text>(true).text, "Băng súng máy 60 viên");

        GunAim.SetOverride(TargetUpLeft, true);
        int fired = 0;
        var seen = new System.Collections.Generic.HashSet<Bullet>();
        float until = Time.time + 1f;
        while (Time.time < until)
        {
            foreach (Bullet b in Object.FindObjectsByType<Bullet>())
                if (seen.Add(b))
                {
                    fired++;
                    Assert.AreEqual(3, b.Damage, "Súng máy 3 sát thương");
                }
            yield return null;
        }
        Assert.That(fired, Is.InRange(6, 8), "Bắn ~7 phát / giây");
    }

    [UnityTest]
    public IEnumerator Aiming_FirstBulletFromMuzzleTowardTarget()
    {
        yield return LoadGame();
        BuyGun();
        yield return null;
        yield return null;
        Assert.IsFalse(Visual.flipX, "Lúc đầu Chumn nhìn phải, súng cầm ngang");
        Assert.AreEqual(0, Object.FindObjectsByType<Bullet>().Length);

        Vector2 target = TargetUpLeft;
        LateAimPress press = new GameObject("LateAimPress").AddComponent<LateAimPress>();
        press.Target = target;
        float timeout = Time.realtimeSinceStartup + 2f;
        while (!press.Pressed && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.IsTrue(press.Pressed, "Chuột giả chưa được bấm");

        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Gun.transform.eulerAngles.z, 0f)), 10f, "Lúc bắn súng vẫn cầm ngang (chưa xoay)");
        Assert.IsFalse(Visual.flipX, "Lúc bắn chưa kịp quay mặt");
        Bullet[] bullets = Object.FindObjectsByType<Bullet>();
        Assert.AreEqual(1, bullets.Length, "Đúng 1 viên sau frame đầu");

        Vector2 grip = Visual.transform.TransformPoint(GunVisual.GetGripLocal(true));
        Vector2 dir = GunVisual.GetAimDirection(grip, target, true);
        Assert.Greater(Vector2.Dot(bullets[0].transform.right, dir), 0.99f, "Viên đầu bay về phía chuột, không theo tư thế cầm ngang");

        Vector2 muzzle = GunVisual.GetMuzzlePosition(grip, dir, true);
        Vector2 fromMuzzle = (Vector2)bullets[0].transform.position - muzzle;
        float offRay = Mathf.Abs(fromMuzzle.x * dir.y - fromMuzzle.y * dir.x);
        Assert.Less(offRay, PixelWorld.CellSize, "Đạn sinh ở đầu nòng đã xoay");
        Assert.GreaterOrEqual(Vector2.Dot(fromMuzzle, dir), -PixelWorld.CellSize, "Đạn không sinh sau đầu nòng");

        yield return null;
        Assert.IsTrue(Visual.flipX, "Giữ chuột phải → quay về phía chuột (bên trái)");
    }

    [UnityTest]
    public IEnumerator ReleaseAim_KeepsFacing_GunRestsHorizontal()
    {
        yield return LoadGame();
        BuyGun();
        GunAim.SetOverride(TargetUpLeft, true);
        yield return null;
        yield return null;
        Assert.IsTrue(Visual.flipX);

        GunAim.SetOverride(TargetUpLeft, false);
        yield return null;
        yield return null;

        Assert.IsTrue(Visual.flipX, "Thả chuột phải vẫn nhìn hướng đang nhìn (không bấm phím)");
        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Gun.transform.eulerAngles.z, 180f)), 10f, "Súng cầm ngang về phía mặt");
        Assert.IsTrue(GunRenderer.flipY, "Quay trái thì lật súng cho khỏi lộn ngược");
    }

    [UnityTest]
    public IEnumerator Attack_HidesGun_ThenShowsAgain()
    {
        yield return LoadGame();
        BuyGun();
        yield return null;
        yield return null;
        bool facing = Visual.flipX;

        PlayerAttack attack = Object.FindAnyObjectByType<PlayerAttack>();
        GunAim.SetOverride(TargetUpLeft, true);
        attack.Attack();
        yield return null;

        Assert.IsTrue(attack.IsAttacking);
        Assert.IsFalse(GunRenderer.enabled, "Đang chém → cất súng");
        Assert.AreEqual(facing, Visual.flipX, "Đang chém không ghi đè hướng mặt");

        float timeout = Time.realtimeSinceStartup + 2f;
        while (attack.IsAttacking && Time.realtimeSinceStartup < timeout)
            yield return null;
        yield return null;

        Assert.IsFalse(attack.IsAttacking, "Chém xong trong 2 giây");
        Assert.IsTrue(GunRenderer.enabled, "Chém xong cầm súng lại");
    }

    [UnityTest]
    public IEnumerator Paused_HoldingRightMouse_DoesNotTurn()
    {
        yield return LoadGame();
        BuyGun();
        yield return null;
        yield return null;
        bool facing = Visual.flipX;

        Time.timeScale = 0f;
        GunAim.SetOverride((Vector2)Movement.transform.position + new Vector2(facing ? 6f : -6f, 0f), true);
        yield return null;
        yield return null;

        Assert.AreEqual(facing, Visual.flipX, "Shop / Pause: không quay mặt");
        Assert.AreEqual(0, Object.FindObjectsByType<Bullet>().Length, "Shop / Pause: không bắn");
    }
}
