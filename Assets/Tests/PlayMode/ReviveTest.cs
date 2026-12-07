using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ReviveTest
{
    private const string SetupHint = " — chạy Tools > Chumn UI > Style Pause + Game Over rồi thử lại";

    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        ChapterRun.Clear();
        Time.timeScale = 1f;
    }

    private static GameManager Game => Object.FindAnyObjectByType<GameManager>();
    private static WaveManager Waves => Object.FindAnyObjectByType<WaveManager>();
    private static PlanetHealth Planet => Object.FindAnyObjectByType<PlanetHealth>();

    private static IEnumerator LoadGameUntilWave()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        float timeout = 10f;
        while (Waves.TotalMeteorCount <= 0 && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.Greater(Waves.TotalMeteorCount, 0, "Wave 1 chưa bắt đầu");
    }

    private static IEnumerator WaitForMeteor()
    {
        float timeout = 8f;
        while (Object.FindAnyObjectByType<MeteorHealth>() == null && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.IsNotNull(Object.FindAnyObjectByType<MeteorHealth>(), "Chưa có thiên thạch nào rơi");
    }

    [UnityTest]
    public IEnumerator StarRevive_ClearsMeteors_HalfHealth_ResumesSameWave()
    {
        yield return LoadGameUntilWave();
        yield return WaitForMeteor();

        int wave = Waves.CurrentWave;
        Game.GameOver();
        Assert.IsTrue(Game.IsGameOver);
        Assert.IsFalse(Game.CanReviveWithStar, "Chưa có STAR thì không hồi sinh được");

        StarWallet.Add(ReviveRules.GetStarCost(0));
        Assert.IsTrue(Game.ReviveWithStar());

        Assert.IsFalse(Game.IsGameOver);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(Game.gameOverPanel.activeSelf);
        Assert.AreEqual(0, StarWallet.Balance, "Trừ đúng 30 STAR");
        Assert.AreEqual(ReviveRules.GetReviveHealth(Planet.MaxHealth), Planet.CurrentHealth);
        Assert.IsTrue(Planet.IsInvulnerable);

        yield return null;
        Assert.IsNull(Object.FindAnyObjectByType<MeteorHealth>(), "Thiên thạch đang rơi phải bị xóa");
        Assert.AreEqual(wave, Waves.CurrentWave, "Chơi tiếp đúng đợt cũ");

        int before = Planet.CurrentHealth;
        Planet.TakeDamage(10);
        Assert.AreEqual(before, Planet.CurrentHealth, "Đang bất tử thì không mất máu");

        yield return WaitForMeteor();
        Assert.Greater(Waves.CurrentMeteorCount, 0, "Đợt chạy lại, bộ đếm có số");

        Assert.AreEqual(ReviveRules.GetStarCost(0) * 2, Game.StarReviveCost, "Lần 2 giá gấp đôi");
    }

    [UnityTest]
    public IEnumerator InvulnerabilityEnds_AfterTwoSeconds()
    {
        yield return LoadGameUntilWave();

        Game.GameOver();
        StarWallet.Add(ReviveRules.GetStarCost(0));
        Game.ReviveWithStar();

        yield return new WaitForSeconds(ReviveRules.InvulnerableSeconds + 0.2f);
        Assert.IsFalse(Planet.IsInvulnerable);

        int before = Planet.CurrentHealth;
        Planet.TakeDamage(5);
        Assert.AreEqual(before - 5, Planet.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator AdButton_WaitsThenRevives_OncePerRun()
    {
        yield return LoadGameUntilWave();

        Game.GameOver();
        ReviveUI ui = Game.gameOverPanel.GetComponent<ReviveUI>();
        Assert.IsNotNull(ui, "GameOverPanel thiếu ReviveUI" + SetupHint);

        yield return new WaitForSecondsRealtime(GameOverSequence.ButtonsDelay + 0.2f);

        Button adButton = Game.gameOverPanel.transform.Find("Buttons/ReviveAdButton").GetComponent<Button>();
        Assert.IsTrue(adButton.interactable);
        adButton.onClick.Invoke();
        Assert.IsTrue(ui.IsWatchingAd);
        Assert.IsTrue(Game.IsGameOver, "Đang xem quảng cáo thì chưa hồi sinh");

        yield return null;
        TMP_Text label = adButton.GetComponentInChildren<TMP_Text>(true);
        Assert.AreEqual(ReviveUI.FormatAdWait(ReviveRules.AdSeconds), label.text);
        Assert.IsFalse(adButton.interactable, "Không bấm lại được khi đang xem");

        yield return new WaitForSecondsRealtime(ReviveRules.AdSeconds + 0.3f);
        Assert.IsFalse(Game.IsGameOver, "Xem xong quảng cáo thì hồi sinh");
        Assert.AreEqual(1, Game.AdRevivesUsed);

        Game.GameOver();
        Assert.IsFalse(Game.CanReviveWithAd, "Mỗi lượt chỉ 1 lần quảng cáo");
        yield return null;
        Assert.IsFalse(adButton.interactable);
        Assert.AreEqual(Loc.Get("revive.ad_used"), label.text);
    }

    [UnityTest]
    public IEnumerator StarButton_ShowsMissingStars_AndMaxTwoRevives()
    {
        yield return LoadGameUntilWave();

        Game.GameOver();
        yield return null;
        Transform star = Game.gameOverPanel.transform.Find("Buttons/ReviveStarButton");
        Assert.IsNotNull(star, "Thiếu nút hồi sinh STAR" + SetupHint);
        TMP_Text label = star.GetComponentInChildren<TMP_Text>(true);
        Assert.AreEqual(Loc.Format("revive.star_short", 30), label.text);
        Assert.IsFalse(star.GetComponent<Button>().interactable);

        StarWallet.Add(1000);
        Assert.IsTrue(Game.ReviveWithStar());
        Game.GameOver();
        Assert.IsTrue(Game.ReviveWithStar());
        Game.GameOver();
        Assert.IsFalse(Game.ReviveWithStar(), "Tối đa 2 lần STAR");
        Assert.AreEqual(1000 - 30 - 60, StarWallet.Balance);
        yield return null;
        Assert.AreEqual(Loc.Get("revive.star_used"), label.text);
    }

    [UnityTest]
    public IEnumerator ClearingWave_GivesWaveStars_OnlyWhenCounted()
    {
        yield return LoadGameUntilWave();

        int before = StarWallet.Balance;
        Waves.OnWaveCleared?.Invoke(4);
        Assert.AreEqual(before + StarWallet.WaveReward, StarWallet.Balance);
        Waves.OnWaveCleared?.Invoke(5);
        Assert.AreEqual(before + StarWallet.WaveReward + StarWallet.BossWaveReward, StarWallet.Balance);

        Waves.MarkTestRun();
        Waves.OnWaveCleared?.Invoke(6);
        Assert.AreEqual(before + StarWallet.WaveReward + StarWallet.BossWaveReward, StarWallet.Balance, "Lượt thử không được STAR");
    }
}
