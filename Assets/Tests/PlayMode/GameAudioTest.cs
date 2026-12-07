using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GameAudioTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn UI > Apply All UI Style rồi thử lại";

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

    private static object ReadField(object target, string field)
    {
        FieldInfo info = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(info, target.GetType().Name + " không có field " + field);
        return info.GetValue(target);
    }

    [UnityTest]
    public IEnumerator PurchaseAndShield_HaveSound()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        Assert.IsNotNull(ReadField(UpgradeManager.Instance, "purchaseSFX") as AudioClip, "Mua đồ chưa có tiếng" + SetupHint);
        Assert.IsNotNull(ReadField(Object.FindFirstObjectByType<ShieldSkill>(), "activateSFX") as AudioClip, "Bật Khiên chưa có tiếng" + SetupHint);
        Assert.IsNotNull(ReadField(Object.FindFirstObjectByType<BombSkill>(), "activateSFX") as AudioClip, "Bom chưa có tiếng" + SetupHint);
        Assert.IsNotNull(ReadField(Object.FindFirstObjectByType<SlowTimeSkill>(), "activateSFX") as AudioClip, "Làm chậm chưa có tiếng" + SetupHint);
        Assert.IsNotNull(ReadField(Object.FindFirstObjectByType<DroneSkill>(), "shootSFX") as AudioClip, "Drone chưa có tiếng" + SetupHint);
        Assert.IsNotNull(ReadField(Object.FindFirstObjectByType<MissileSkill>(), "launchSFX") as AudioClip, "Tên lửa chưa có tiếng" + SetupHint);
    }

    [UnityTest]
    public IEnumerator EveryMeteorPrefab_HasDestroySound()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        MeteorSpawner spawner = Object.FindFirstObjectByType<MeteorSpawner>();

        foreach (string field in new[] { "smallMeteorPrefab", "normalMeteorPrefab", "bigMeteorPrefab", "bossMeteorPrefab" })
        {
            GameObject prefab = ReadField(spawner, field) as GameObject;
            Assert.IsNotNull(prefab, field + " chưa gán");

            MeteorHealth health = prefab.GetComponentInChildren<MeteorHealth>(true);
            Assert.IsNotNull(ReadField(health, "destroySFX") as AudioClip, prefab.name + " chưa có tiếng khi bị phá" + SetupHint);
        }
    }
}
