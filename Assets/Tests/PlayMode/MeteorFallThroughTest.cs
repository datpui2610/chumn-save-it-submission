using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MeteorFallThroughTest
{
    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    [UnityTest]
    public IEnumerator MeteorBelowShip_CountsAsImpact_Once()
    {
        yield return LoadGame();

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        PlanetHealth planet = Object.FindAnyObjectByType<PlanetHealth>();
        int health = planet.CurrentHealth;

        Vector3 below = new Vector3(0f, spawner.ImpactY - MeteorHealth.FallThroughMargin - 1f, 0f);
        MeteorHealth meteor = Object.Instantiate(spawner.smallMeteorPrefab, below, Quaternion.identity).GetComponent<MeteorHealth>();
        meteor.GetComponent<Collider2D>().enabled = false;

        int destroyedEvents = 0;
        meteor.OnMeteorDestroyed += _ => destroyedEvents++;

        for (int i = 0; i < 5 && meteor != null; i++)
            yield return new WaitForFixedUpdate();
        yield return null;

        Assert.IsTrue(meteor == null, "Thiên thạch lọt dưới tàu phải bị xóa");
        Assert.AreEqual(1, destroyedEvents, "Bộ đếm Wave phải giảm đúng 1 lần");
        Assert.Less(planet.CurrentHealth, health, "Lọt qua tàu vẫn tính là đâm tàu (trừ máu)");
    }

    [UnityTest]
    public IEnumerator MeteorAboveShip_NotTouched()
    {
        yield return LoadGame();

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        MeteorHealth meteor = Object.Instantiate(spawner.smallMeteorPrefab, new Vector3(0f, spawner.ImpactY + 10f, 0f), Quaternion.identity).GetComponent<MeteorHealth>();
        meteor.GetComponent<Rigidbody2D>().simulated = false;

        for (int i = 0; i < 5; i++)
            yield return new WaitForFixedUpdate();

        Assert.IsTrue(meteor != null, "Thiên thạch còn trên tàu không được tự xóa");
        Object.Destroy(meteor.gameObject);
    }
}
