using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class EffectCleanupTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const float MaxWait = 4f;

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
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        Time.timeScale = 1f;
    }

    private static int CountEffects()
    {
        return SceneManager.GetActiveScene().GetRootGameObjects()
            .Count(go => go.name.StartsWith("Explosion") || go.name.StartsWith("Impact"));
    }

    private static IEnumerator WaitForMeteor(System.Action<MeteorHealth> found)
    {
        for (float t = 0f; t < 8f; t += Time.unscaledDeltaTime)
        {
            MeteorHealth meteor = Object.FindFirstObjectByType<MeteorHealth>();
            if (meteor != null)
            {
                found(meteor);
                yield break;
            }

            yield return null;
        }

        Assert.Fail("Không có meteor nào xuất hiện");
    }

    private static IEnumerator AssertEffectsDisappear()
    {
        Assert.Greater(CountEffects(), 0, "Hiệu ứng phải được tạo ra");

        for (float t = 0f; t < MaxWait && CountEffects() > 0; t += Time.unscaledDeltaTime)
            yield return null;

        Assert.AreEqual(0, CountEffects(), "Hiệu ứng không tự xóa");
    }

    [UnityTest]
    public IEnumerator Explosion_RemovedAfterMeteorDestroyed()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        MeteorHealth meteor = null;
        yield return WaitForMeteor(m => meteor = m);

        meteor.TakeDamage(999999);
        yield return null;

        yield return AssertEffectsDisappear();
    }

    [UnityTest]
    public IEnumerator ImpactFlame_RemovedAfterMeteorHitsShip()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        MeteorHealth meteor = null;
        yield return WaitForMeteor(m => meteor = m);

        typeof(MeteorHealth).GetMethod("Impact", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(meteor, null);
        yield return null;

        yield return AssertEffectsDisappear();
    }
}
