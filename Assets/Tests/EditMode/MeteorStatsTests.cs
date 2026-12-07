using NUnit.Framework;
using UnityEngine;

public class MeteorStatsTests
{
    private const float Tolerance = 0.0001f;

    private GameObject meteorObject;
    private GameObject difficultyObject;

    [TearDown]
    public void TearDown()
    {
        if (meteorObject != null) Object.DestroyImmediate(meteorObject);
        if (difficultyObject != null) Object.DestroyImmediate(difficultyObject);
    }

    private MeteorType CreateMeteor(MeteorType.Type type)
    {
        meteorObject = new GameObject("TestMeteor");
        MeteorType meteor = meteorObject.AddComponent<MeteorType>();
        meteor.meteorType = type;
        return meteor;
    }

    private DifficultyManager CreateDifficulty()
    {
        difficultyObject = new GameObject("TestDifficulty");
        return difficultyObject.AddComponent<DifficultyManager>();
    }

    [TestCase(MeteorType.Type.Small, 1, 1, 1.5f)]
    [TestCase(MeteorType.Type.Normal, 2, 1, 1.0f)]
    [TestCase(MeteorType.Type.Big, 3, 3, 0.7f)]
    [TestCase(MeteorType.Type.Boss, 15, 20, 0.3f)]
    public void BaseStats_MatchGameTable(MeteorType.Type type, int hp, int dmg, float speed)
    {
        MeteorType meteor = CreateMeteor(type);

        meteor.ApplyBaseStats();

        Assert.AreEqual(hp, meteor.health, "HP");
        Assert.AreEqual(dmg, meteor.impactDamage, "Damage");
        Assert.AreEqual(speed, meteor.speedMultiplier, Tolerance, "Speed");
    }

    [TestCase(1, 15, 20, 0.30f)]
    [TestCase(5, 20, 20, 0.324f)]
    [TestCase(10, 26, 21, 0.354f)]
    [TestCase(15, 32, 22, 0.384f)]
    [TestCase(20, 38, 22, 0.414f)]
    public void BossStats_ScaleWithWave(int wave, int hp, int dmg, float speed)
    {
        MeteorType boss = CreateMeteor(MeteorType.Type.Boss);
        DifficultyManager difficulty = CreateDifficulty();

        boss.ApplyBaseStats();
        boss.ApplyDifficulty(difficulty, wave);

        Assert.AreEqual(hp, boss.health, "HP");
        Assert.AreEqual(dmg, boss.impactDamage, "Damage");
        Assert.AreEqual(speed, boss.speedMultiplier, Tolerance, "Speed");
    }

    [Test]
    public void Difficulty_CapsAtWave100()
    {
        DifficultyManager difficulty = CreateDifficulty();

        Assert.AreEqual(1.5f, difficulty.GetSpeedMultiplier(1f, 100), Tolerance, "Speed tối đa 1.5x");
        Assert.AreEqual(3, difficulty.GetDamage(1, 100), "Damage tối đa +2");
        Assert.AreEqual(5, difficulty.GetHealth(2, 100), "HP tối đa 2.5x");
    }
}
