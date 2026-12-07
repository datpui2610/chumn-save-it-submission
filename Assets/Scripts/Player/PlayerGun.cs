using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerGun : MonoBehaviour
{
    public const int FireMouseButton = 1;

    [Header("Gun")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private LayerMask meteorLayer;
    [SerializeField] private GunVisual gunVisual;

    [Header("Gun Stats")]
    [SerializeField] private float fireRate = 4f;
    [SerializeField] private float bulletSpeed = 25f;
    [SerializeField] private int bulletDamage = 1;

    [Header("Muzzle Flash")]
    [SerializeField] private Color muzzleFlashColor = new Color(1f, 0.9f, 0.5f, 1f);
    [SerializeField] private float muzzleFlashSize = 1.2f;

    [Header("Gun SFX")]
    [SerializeField] private AudioClip shootSFX;

    private GameManager gameManager;

    private WaveManager waveManager;

    private float nextFireTime = 0f;

    private static readonly Color ReloadTextColor = new Color(1f, 0.85f, 0.3f);
    private const float ReloadTextHeight = 2.5f;
    private const float ReloadTextSize = 7f;

    public GunMagazine Magazine { get; } = new GunMagazine();

    private void Start()
    {
        gameManager =
            FindAnyObjectByType<GameManager>();

        waveManager = FindAnyObjectByType<WaveManager>();
        if (waveManager != null)
            waveManager.OnWaveStarted += HandleWaveStarted;

        if (firePoint == null)
        {
            Debug.LogError(
                "❌ PlayerGun chưa được gán Fire Point!"
            );
        }

        if (bulletPrefab == null)
        {
            Debug.LogError(
                "❌ PlayerGun chưa được gán Bullet Prefab!"
            );
        }
    }

    private void OnDestroy()
    {
        if (waveManager != null)
            waveManager.OnWaveStarted -= HandleWaveStarted;
    }

    private void HandleWaveStarted(int wave)
    {
        Magazine.Refill();
    }

    private void Update()
    {
        if (UpgradeManager.Instance != null)
            Magazine.SetCapacity(GunMagazine.GetCapacity(UpgradeManager.Instance.GunLevel));

        Magazine.Tick(Time.deltaTime);

        bool isPlaying =
            gameManager == null ||
            gameManager.IsPlaying();

        bool hasGun =
            UpgradeManager.Instance != null &&
            UpgradeManager.Instance.HasGun;

        bool pointerOverUi =
            GunAim.IsPointerOverUi();

        if (ShouldFire(isPlaying, Time.timeScale, hasGun, pointerOverUi, GunAim.IsHeld()) &&
            Time.time >= nextFireTime &&
            Magazine.TryUse())
        {
            Shoot();

            if (Magazine.IsReloading)
                FloatingText.Spawn(Loc.Get("float.reload"), transform.position + Vector3.up * ReloadTextHeight, ReloadTextColor, ReloadTextSize);

            nextFireTime =
                Time.time +
                1f / GetFireRate();
        }
    }

    public static bool ShouldFire(bool isPlaying, float timeScale, bool hasGun, bool pointerOverUi, bool mouseHeld)
    {
        return isPlaying &&
               timeScale != 0f &&
               hasGun &&
               !pointerOverUi &&
               mouseHeld;
    }

    private float GetFireRate()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        return upgrades != null ? UpgradeManager.GetGunFireRate(upgrades.GunLevel) : fireRate;
    }

    private float GetBulletSpeed()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        return upgrades != null ? UpgradeManager.GetGunBulletSpeed(upgrades.GunLevel) : bulletSpeed;
    }

    private void Shoot()
    {
        if (firePoint == null ||
            bulletPrefab == null)
        {
            return;
        }

        Vector2 shootDirection =
            firePoint.right;

        Vector3 spawnPosition =
            firePoint.position;

        if (gunVisual != null && gunVisual.IsShown)
        {
            shootDirection = gunVisual.GetShotDirection();
            spawnPosition = gunVisual.GetShotOrigin(shootDirection);
            gunVisual.Kick();
        }

        UpgradeManager upgrades = UpgradeManager.Instance;
        int damage = upgrades != null ? Mathf.Max(bulletDamage, upgrades.GunDamage) : bulletDamage;

        Bullet bullet =
            Instantiate(
                bulletPrefab,
                spawnPosition,
                Quaternion.identity
            );

        bullet.Init(
            shootDirection,
            GetBulletSpeed(),
            damage,
            meteorLayer
        );

        FlashEffect.Spawn(
            spawnPosition,
            muzzleFlashColor,
            muzzleFlashSize,
            0.06f
        );

        if (shootSFX != null &&
            AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                shootSFX
            );
        }
    }
}
