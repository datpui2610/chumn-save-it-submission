using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FreeSpinTest
{
    private const string SetupHint = " — chạy Tools > Chumn UI > Style Pause + Game Over rồi thử lại";

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
        Time.timeScale = 1f;
    }

    private static WaveManager Waves => Object.FindAnyObjectByType<WaveManager>();

    private static IEnumerator LoadGameWithFuture()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Waves.StopWaves();

        SkinSettings[] all = SkinSettings.CreateDefaults();
        SkinManager.UnlockAll(all);
        SkinManager.Equip(all.First(s => s.skinId == "ship_ocean"));
        SkinApplier applier = new GameObject("TestSkinApplier").AddComponent<SkinApplier>();
        applier.Configure(all.Select(SkinData.Create).ToArray());
        applier.Apply();
    }

    private static int PoolLevels()
    {
        return FreeSpinMath.Pool.Sum(id => ShopCatalog.Instance.GetLevel(id));
    }

    private static FreeSpinScreen Screen()
    {
        FreeSpinScreen screen = Object.FindAnyObjectByType<FreeSpinScreen>();
        Assert.IsNotNull(screen, "Thiếu FreeSpinScreen trên GameManager" + SetupHint);
        return screen;
    }

    [UnityTest]
    public IEnumerator Wave5_ShowsSpin_GrantsWinner_BlocksPause_ThenCloses()
    {
        yield return LoadGameWithFuture();
        FreeSpinScreen screen = Screen();

        Waves.OnWaveCleared?.Invoke(4);
        Assert.IsFalse(screen.IsShowing, "Đợt 4 không quay");

        int before = PoolLevels();
        Waves.OnWaveCleared?.Invoke(5);
        Assert.IsTrue(screen.IsShowing, "Đợt 5: hiện bảng quay thưởng");
        Assert.IsTrue(FreeSpinScreen.IsAnyShowing);
        Assert.AreEqual(0f, Time.timeScale, "Game dừng khi quay");
        Assert.AreEqual(before + 1, PoolLevels(), "Đúng 1 kỹ năng +1 cấp");
        Assert.AreEqual(1, ShopCatalog.Instance.GetLevel(screen.WinnerId), "Món trúng là món được cộng");

        PauseManager pause = Object.FindAnyObjectByType<PauseManager>();
        pause.Pause();
        Assert.IsFalse(pause.IsPaused, "Đang quay thì Pause bỏ qua");

        yield return new WaitForSecondsRealtime(FreeSpinMath.TotalSpinTime + 0.3f);
        Assert.IsTrue(screen.IsStopped, "Quay ~3 giây rồi dừng");
        string winnerName = Loc.Get("shop.item." + screen.WinnerId.ToString().ToLowerInvariant() + ".name");
        Assert.AreEqual(Loc.Format("freespin.won", winnerName), screen.ResultText.text);

        Button next = screen.ContinueButton;
        Assert.IsNotNull(next, "Thiếu nút TIẾP TỤC" + SetupHint);
        next.onClick.Invoke();
        next.onClick.Invoke();
        yield return null;
        Assert.IsFalse(screen.IsShowing);
        Assert.IsFalse(FreeSpinScreen.IsAnyShowing);
        Assert.AreEqual(1f, Time.timeScale, "Đóng bảng trả lại tốc độ game");
        Assert.AreEqual(before + 1, PoolLevels(), "Bấm đúp không cộng thêm");
    }

    [UnityTest]
    public IEnumerator Feel_EdgeFade_RaysConfetti_ContinueDelayed()
    {
        yield return LoadGameWithFuture();
        FreeSpinScreen screen = Screen();
        Waves.OnWaveCleared?.Invoke(5);
        yield return new WaitForSecondsRealtime(FreeSpinMath.IntroDuration + 0.2f);

        Assert.IsNotNull(GameObject.Find("MarkerTop"), "Tam giác chỉ trên" + SetupHint);
        Assert.IsNotNull(GameObject.Find("MarkerBottom"), "Tam giác chỉ dưới" + SetupHint);
        CanvasGroup[] groups = Object.FindObjectsByType<CanvasGroup>().Where(g => g.name.StartsWith("SpinCard")).ToArray();
        Assert.Greater(groups.Length, 5);
        Assert.IsTrue(groups.Any(g => g.alpha < 0.6f), "Thẻ ở mép mờ");
        Assert.IsTrue(groups.Any(g => g.alpha > 0.99f), "Thẻ giữa rõ");

        screen.Skip();
        yield return null;
        Assert.IsTrue(screen.IsStopped);
        Assert.IsFalse(screen.ContinueButton.gameObject.activeSelf, "Vừa dừng chưa hiện TIẾP TỤC");
        Transform confetti = GameObject.Find("Confetti").transform;
        Assert.Greater(confetti.childCount, 10, "Ô pixel bắn tung");

        yield return new WaitForSecondsRealtime(FreeSpinMath.ContinueDelay + 0.1f);
        Assert.IsTrue(screen.ContinueButton.gameObject.activeSelf, "TIẾP TỤC hiện sau 0,5 s");
        Image rays = GameObject.Find("Rays").GetComponent<Image>();
        Assert.Greater(rays.color.a, 0.3f, "Tia sáng sau thẻ trúng");
        Assert.IsNotNull(rays.sprite);

        screen.ContinueButton.onClick.Invoke();
        yield return null;
        Assert.AreEqual(0, confetti.childCount, "Đóng bảng dọn hết ô pixel");
    }

    [UnityTest]
    public IEnumerator ClickWhileSpinning_JumpsToResult_AutoCloses()
    {
        yield return LoadGameWithFuture();
        FreeSpinScreen screen = Screen();

        Waves.OnWaveCleared?.Invoke(15);
        Assert.IsTrue(screen.IsShowing);
        screen.Skip();
        yield return null;
        Assert.IsTrue(screen.IsStopped, "Bấm khi đang quay → tới kết quả ngay");

        yield return new WaitForSecondsRealtime(FreeSpinMath.AutoCloseDelay + 0.3f);
        Assert.IsFalse(screen.IsShowing, "Dừng xong 2 giây tự đóng");
    }

    [UnityTest]
    public IEnumerator OwnedDrone_NotInStrip_PoolMaxed_SpinsOtherItems_AllMaxed_NoSpin()
    {
        yield return LoadGameWithFuture();
        FreeSpinScreen screen = Screen();
        ShopCatalog.Instance.TryGrantFreeLevel(ShopItemId.Drone);

        Waves.OnWaveCleared?.Invoke(5);
        Assert.IsTrue(screen.IsShowing);
        CollectionAssert.DoesNotContain(screen.Candidates, ShopItemId.Drone, "Drone đã mua thì không vào dải");
        screen.Skip();
        screen.ContinueButton.onClick.Invoke();
        yield return null;

        foreach (ShopItemId id in FreeSpinMath.Pool)
            while (ShopCatalog.Instance.TryGrantFreeLevel(id)) { }
        Waves.OnWaveCleared?.Invoke(15);
        Assert.IsTrue(screen.IsShowing, "Kỹ năng đã tối đa → quay món tàu còn lại");
        CollectionAssert.AreEquivalent(new[] { ShopItemId.AutoRepair, ShopItemId.CoinBonus }, screen.Candidates);
        foreach (Image icon in Object.FindObjectsByType<Image>().Where(i => i.name == "Icon" && i.transform.parent.name.StartsWith("SpinCard")))
            Assert.IsNotNull(icon.sprite, "Thẻ phải có icon");
        screen.Skip();
        screen.ContinueButton.onClick.Invoke();
        yield return null;

        foreach (ShopItemId id in System.Enum.GetValues(typeof(ShopItemId)))
            while (ShopCatalog.Instance.TryGrantFreeLevel(id)) { }
        Waves.OnWaveCleared?.Invoke(20);
        Assert.IsFalse(screen.IsShowing, "Không còn món nào → không hiện bảng");
        Assert.IsFalse(FreeSpinScreen.IsAnyShowing);
    }

    [UnityTest]
    public IEnumerator RealWave_ShopOpensOnlyAfterSpinCloses()
    {
        yield return LoadGameWithFuture();
        FreeSpinScreen screen = Screen();
        ShopManager shop = Object.FindAnyObjectByType<ShopManager>();
        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();

        Waves.startingSpawnInterval = 0.05f;
        Waves.minimumSpawnInterval = 0.05f;
        Waves.StartWaves(5);
        float timeout = Time.realtimeSinceStartup + 20f;
        while (spawner.CurrentMeteorCount > 0 && Time.realtimeSinceStartup < timeout)
        {
            foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
                meteor.TakeDamage(999);
            yield return null;
        }

        timeout = Time.realtimeSinceStartup + 6f;
        while (!screen.IsShowing && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.IsTrue(screen.IsShowing, "Hết đợt 5 → quay thưởng");
        Assert.IsFalse(shop.IsShopOpen, "Cửa hàng chờ quay xong");

        screen.Skip();
        screen.ContinueButton.onClick.Invoke();
        yield return null;
        yield return null;
        Assert.IsTrue(shop.IsShopOpen, "Đóng bảng → mở cửa hàng");
    }

    [UnityTest]
    public IEnumerator Strip_CardsHaveIconAndName()
    {
        yield return LoadGameWithFuture();
        FreeSpinScreen screen = Screen();
        Waves.OnWaveCleared?.Invoke(5);
        yield return null;

        Image[] icons = screen.GetComponentsInChildren<Image>(false).Where(i => i.name == "Icon").ToArray();
        if (icons.Length == 0)
            icons = Object.FindObjectsByType<Image>().Where(i => i.name == "Icon" && i.transform.parent.name.StartsWith("SpinCard")).ToArray();
        Assert.Greater(icons.Length, 5, "Dải có nhiều thẻ" + SetupHint);
        Assert.IsTrue(icons.All(i => i.sprite != null), "Thẻ nào cũng có icon");
        TMP_Text[] names = Object.FindObjectsByType<TMP_Text>().Where(t => t.name == "Name" && t.transform.parent.name.StartsWith("SpinCard")).ToArray();
        Assert.IsTrue(names.All(n => !string.IsNullOrEmpty(n.text)));
        var expected = screen.Candidates.Select(id => Loc.Get("shop.item." + id.ToString().ToLowerInvariant() + ".name")).ToArray();
        Assert.IsTrue(names.All(n => expected.Contains(n.text)), "Tên thẻ = tên món trong dải (không bị chữ dịch cố định đè)");
        if (screen.Candidates.Length > 1)
            Assert.Greater(names.Select(n => n.text).Distinct().Count(), 1, "Dải có nhiều món khác nhau");
    }
}
