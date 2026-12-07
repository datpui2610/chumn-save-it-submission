using UnityEngine;
using System.Collections;

public class MeteorSpawner : MonoBehaviour
{
    [Header("Meteor Prefabs")]
    public GameObject normalMeteorPrefab;
    public GameObject smallMeteorPrefab;
    public GameObject bigMeteorPrefab;

    [Header("References")]
    public DifficultyManager difficultyManager;
    public GameManager gameManager;

    [Header("Spawn Position")]
    public float minX = -9f;
    public float maxX = 9f;
    public float spawnY = 16f;

    [Header("Spawn Warning")]
    [SerializeField] private float spawnWarningTime = 0.6f;

    [Header("Boss")]
    [SerializeField] private GameObject bossMeteorPrefab;
    [SerializeField] private float bossSpawnRangeX = 5f;

    [Header("Chapter Look")]
    [SerializeField] private Material fireTrailMaterial;

    public const float BossWarningScale = 2.5f;

    private int pendingSpawns = 0;

    private Collider2D bossCollider;

    public bool CanSpawnBoss => bossMeteorPrefab != null;

    public GameObject BossMeteorPrefab => bossMeteorPrefab;

    private Color meteorTint = Color.white;
    private Color bossTint = Color.white;
    private bool fireTrail;

    public void SetLook(Color meteorColor, Color bossColor, bool withFireTrail)
    {
        meteorTint = meteorColor;
        bossTint = bossColor;
        fireTrail = withFireTrail;
    }

    public float WindRatio { get; set; }

    private const float DefaultImpactY = -9.3f;

    private bool impactYReady;
    private float impactY = DefaultImpactY;

    public float ImpactY
    {
        get
        {
            if (!impactYReady)
            {
                impactYReady = true;
                GameObject ground = GameObject.FindWithTag("Ground");
                Collider2D groundCollider = ground != null ? ground.GetComponent<Collider2D>() : null;
                impactY = groundCollider != null ? groundCollider.bounds.max.y : DefaultImpactY;
            }

            return impactY;
        }
    }

    public static float GetSpawnX(float landingX, float windRatio, float spawnY, float impactY)
    {
        return landingX - windRatio * (spawnY - impactY);
    }

    public int CurrentMeteorCount
    {
        get;
        private set;
    }

    public System.Action<int> OnMeteorCountChanged;

    public System.Action<MeteorHealth> OnBossSpawned;

    public IEnumerator SpawnWave(
        int meteorCount,
        float spawnInterval,
        int wave,
        bool spawnBoss = false
    )
    {
        if (spawnBoss && CanSpawnBoss)
        {
            if (gameManager != null &&
                gameManager.IsGameOver)
            {
                yield break;
            }

            float bossX =
                Random.Range(
                    -bossSpawnRangeX,
                    bossSpawnRangeX
                );

            float bossWind = WindRatio;
            bossX = GetSpawnX(bossX, bossWind, spawnY, ImpactY);

            if (spawnWarningTime > 0f)
            {
                StartCoroutine(
                    SpawnWithWarning(
                        bossMeteorPrefab,
                        wave,
                        bossX,
                        bossWind,
                        BossWarningScale
                    )
                );
            }
            else
            {
                SpawnMeteor(
                    bossMeteorPrefab,
                    wave,
                    bossX,
                    bossWind
                );
            }

            yield return new WaitForSeconds(
                spawnInterval
            );
        }

        wave1SmallSpawned = 0;

        for (int i = 0; i < meteorCount; i++)
        {
            if (gameManager != null &&
                gameManager.IsGameOver)
            {
                yield break;
            }

            GameObject meteorPrefab =
                GetMeteorPrefab(wave);

            float spawnX =
                Random.Range(
                    minX,
                    maxX
                );

            float windRatio = WindRatio;
            spawnX = GetSpawnX(spawnX, windRatio, spawnY, ImpactY);

            if (spawnWarningTime > 0f)
            {
                StartCoroutine(
                    SpawnWithWarning(
                        meteorPrefab,
                        wave,
                        spawnX,
                        windRatio
                    )
                );
            }
            else
            {
                SpawnMeteor(
                    meteorPrefab,
                    wave,
                    spawnX,
                    windRatio
                );
            }

            yield return new WaitForSeconds(
                spawnInterval
            );
        }

        while (pendingSpawns > 0)
        {
            yield return null;
        }
    }

    private IEnumerator SpawnWithWarning(
        GameObject meteorPrefab,
        int wave,
        float spawnX,
        float windRatio,
        float warningScale = 1f
    )
    {
        pendingSpawns++;

        WarningMarker.Spawn(
            new Vector3(
                spawnX,
                spawnY,
                0f
            ),
            spawnWarningTime,
            warningScale
        );

        yield return new WaitForSeconds(
            spawnWarningTime
        );

        pendingSpawns =
            Mathf.Max(
                pendingSpawns - 1,
                0
            );

        SpawnMeteor(
            meteorPrefab,
            wave,
            spawnX,
            windRatio
        );
    }

    public void SpawnExtra(
        GameObject meteorPrefab,
        int wave,
        float landingX,
        float speedMultiplier,
        float warningTime,
        float warningScale,
        Color warningColor
    )
    {
        float windRatio = WindRatio;
        float spawnX = GetSpawnX(landingX, windRatio, spawnY, ImpactY);

        StartCoroutine(
            SpawnExtraWithWarning(
                meteorPrefab,
                wave,
                spawnX,
                windRatio,
                speedMultiplier,
                warningTime,
                warningScale,
                warningColor
            )
        );
    }

    private IEnumerator SpawnExtraWithWarning(
        GameObject meteorPrefab,
        int wave,
        float spawnX,
        float windRatio,
        float speedMultiplier,
        float warningTime,
        float warningScale,
        Color warningColor
    )
    {
        pendingSpawns++;

        if (warningTime > 0f)
        {
            WarningMarker.Spawn(
                new Vector3(spawnX, spawnY, 0f),
                warningTime,
                warningScale,
                warningColor
            );

            yield return new WaitForSeconds(
                warningTime
            );
        }

        pendingSpawns =
            Mathf.Max(
                pendingSpawns - 1,
                0
            );

        SpawnMeteor(
            meteorPrefab,
            wave,
            spawnX,
            windRatio,
            speedMultiplier
        );
    }

    public const int Wave1MaxSmall = 2;
    private int wave1SmallSpawned;

    public static bool IsWave1Small(int roll, int smallSpawnedSoFar)
    {
        return roll < 70 && smallSpawnedSoFar < Wave1MaxSmall;
    }

    private GameObject GetMeteorPrefab(int wave)
    {
        int roll =
            Random.Range(
                0,
                100
            );

        if (wave == 1)
        {
            if (IsWave1Small(roll, wave1SmallSpawned))
            {
                wave1SmallSpawned++;
                return smallMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 2)
        {
            if (roll < 30)
            {
                return smallMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 3)
        {
            if (roll < 30)
            {
                return smallMeteorPrefab;
            }

            if (roll < 40)
            {
                return bigMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 4)
        {
            if (roll < 30)
            {
                return smallMeteorPrefab;
            }

            if (roll < 45)
            {
                return bigMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 5)
        {
            if (roll < 25)
            {
                return smallMeteorPrefab;
            }

            if (roll < 45)
            {
                return bigMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 6)
        {
            if (roll < 25)
            {
                return smallMeteorPrefab;
            }

            if (roll < 50)
            {
                return bigMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 7)
        {
            if (roll < 25)
            {
                return smallMeteorPrefab;
            }

            if (roll < 55)
            {
                return bigMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (wave == 8)
        {
            if (roll < 20)
            {
                return smallMeteorPrefab;
            }

            if (roll < 55)
            {
                return bigMeteorPrefab;
            }

            return normalMeteorPrefab;
        }

        if (roll < 20)
        {
            return smallMeteorPrefab;
        }

        if (roll < 60)
        {
            return bigMeteorPrefab;
        }

        return normalMeteorPrefab;
    }

    private void SpawnMeteor(
        GameObject meteorPrefab,
        int wave,
        float spawnX,
        float windRatio,
        float speedBonus = 1f
    )
    {
        if (gameManager != null &&
            gameManager.IsGameOver)
        {
            return;
        }

        if (meteorPrefab == null)
        {
            Debug.LogWarning(
                "Meteor Prefab chưa được gán!"
            );

            return;
        }

        Vector3 spawnPosition =
            new Vector3(
                spawnX,
                spawnY,
                0f
            );

        GameObject meteor =
            Instantiate(
                meteorPrefab,
                spawnPosition,
                Quaternion.identity
            );

        MeteorType meteorType =
            meteor.GetComponent<MeteorType>();

        if (meteorType != null)
        {
            meteorType.ApplyBaseStats();

            meteorType.ApplyDifficulty(
                difficultyManager,
                wave
            );
        }

        MeteorHealth meteorHealth =
            meteor.GetComponent<MeteorHealth>();

        if (meteorHealth != null)
        {
            meteorHealth.maxHealth =
                meteorType != null
                    ? meteorType.health
                    : meteorHealth.maxHealth;

            meteorHealth.impactDamage =
                meteorType != null
                    ? meteorType.impactDamage
                    : meteorHealth.impactDamage;

            meteorHealth.SetupStats();

            meteorHealth.OnMeteorDestroyed +=
                HandleMeteorDestroyed;
        }

        MeteorMovement meteorMovement =
            meteor.GetComponent<MeteorMovement>();

        if (meteorMovement != null)
        {
            meteorMovement.SetupSpeed();

            meteorMovement.SetWind(windRatio);

            if (speedBonus != 1f)
            {
                meteorMovement.SetSpeedBonus(speedBonus);
            }
        }

        bool isBoss =
            meteorType != null &&
            meteorType.meteorType == MeteorType.Type.Boss;

        SpriteRenderer meteorSprite =
            meteor.GetComponent<SpriteRenderer>();

        if (meteorSprite != null)
        {
            meteorSprite.color *= isBoss ? bossTint : meteorTint;
        }

        if (fireTrail)
        {
            MeteorFireTrail.Attach(
                meteor,
                fireTrailMaterial,
                isBoss
            );
        }

        Collider2D meteorCollider =
            meteor.GetComponent<Collider2D>();

        if (meteorType != null &&
            meteorType.meteorType == MeteorType.Type.Boss)
        {
            RegisterBoss(
                meteorHealth,
                meteorCollider
            );
        }
        else if (bossCollider != null &&
                 bossCollider.enabled &&
                 meteorCollider != null)
        {
            Physics2D.IgnoreCollision(
                meteorCollider,
                bossCollider
            );
        }
    }

    private void RegisterBoss(
        MeteorHealth bossHealth,
        Collider2D collider
    )
    {
        bossCollider =
            collider;

        if (bossCollider != null)
        {
            MeteorHealth[] meteors =
                FindObjectsByType<MeteorHealth>();

            foreach (MeteorHealth other in meteors)
            {
                if (other == bossHealth)
                    continue;

                Collider2D otherCollider =
                    other.GetComponent<Collider2D>();

                if (otherCollider != null &&
                    otherCollider.enabled)
                {
                    Physics2D.IgnoreCollision(
                        bossCollider,
                        otherCollider
                    );
                }
            }
        }

        if (bossHealth != null)
        {
            OnBossSpawned?.Invoke(
                bossHealth
            );
        }
    }

    private void HandleMeteorDestroyed(
        MeteorHealth meteor
    )
    {
        if (meteor == null)
            return;

        meteor.OnMeteorDestroyed -=
            HandleMeteorDestroyed;

        CurrentMeteorCount =
            Mathf.Max(
                CurrentMeteorCount - 1,
                0
            );

        OnMeteorCountChanged?.Invoke(
            CurrentMeteorCount
        );
    }

    public void SetMeteorCount(
        int meteorCount
    )
    {
        CurrentMeteorCount =
            Mathf.Max(
                meteorCount,
                0
            );

        OnMeteorCountChanged?.Invoke(
            CurrentMeteorCount
        );
    }

    public void StopSpawning()
    {
        StopAllCoroutines();

        pendingSpawns = 0;
    }

    public void ResetMeteorCounter()
    {
        CurrentMeteorCount = 0;

        OnMeteorCountChanged?.Invoke(
            CurrentMeteorCount
        );
    }
}
