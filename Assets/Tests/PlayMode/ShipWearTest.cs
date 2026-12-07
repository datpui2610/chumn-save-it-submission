using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ShipWearTest
{
    [SetUp]
    public void SetUp()
    {
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        GameSave.ClearAll();
        ChapterRun.Clear(); RunCarryOver.Clear();
    }

    [UnityTest]
    public IEnumerator LowHealth_ShowsSootMarksAndSmoke_HealRemovesIt()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();

        PlanetHealth health = Object.FindAnyObjectByType<PlanetHealth>();
        ShipWear wear = health.GetComponent<ShipWear>();
        Assert.IsNotNull(wear, "PlanetDamageFeedback phải tự gắn ShipWear");
        yield return null;
        Assert.IsTrue(wear.Overlay == null || !wear.Overlay.enabled, "Máu đầy: chưa có vết cháy");

        health.TakeDamage(health.CurrentHealth - 25);
        yield return null;
        int lightMarks = wear.MarkCellCount;
        Assert.IsTrue(wear.Overlay != null && wear.Overlay.enabled, "Dưới 30% máu: hiện vết cháy");
        Assert.Greater(lightMarks, 0, "Có vết cháy trên thân tàu");

        health.TakeDamage(health.CurrentHealth - 5);
        yield return null;
        Assert.Greater(wear.MarkCellCount, lightMarks, "Máu thấp hơn → nhiều vết hơn");
        Assert.Less(wear.MarkCellCount, wear.HullCellCount * 0.12f, "Gần hết máu vẫn phải thấy rõ thân tàu");

        yield return new WaitForSeconds(0.5f);
        ParticleSystem smoke = wear.Overlay.transform.parent.Find("ShipSmoke").GetComponent<ParticleSystem>();
        Assert.Greater(smoke.particleCount, 0, "Có khói bốc lên");

        health.Heal(health.MaxHealth);
        yield return null;
        Assert.IsFalse(wear.Overlay.enabled, "Hồi đầy máu: hết vết cháy");
        Assert.AreEqual(0, wear.MarkCellCount);
    }
}
