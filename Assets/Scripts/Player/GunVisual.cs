using UnityEngine;

public class GunVisual : MonoBehaviour
{
    private const float GripLocalX = 9f / 32f;
    private const float GripLocalY = -5f / 32f;

    [SerializeField] private SpriteRenderer playerVisual;
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private Sprite rifleSprite;
    [SerializeField] private Sprite machineGunSprite;

    private Sprite pistolSprite;
    public Sprite RifleSprite => rifleSprite;
    public Sprite MachineGunSprite => machineGunSprite;

    private static int Level => UpgradeManager.Instance != null ? UpgradeManager.Instance.GunLevel : 0;
    private bool UsingMachineGun => machineGunSprite != null && UpgradeManager.IsMachineGun(Level);
    private bool UsingRifle => rifleSprite != null && !UsingMachineGun && Level >= 2;
    private Vector2 MuzzleOffsetCells => UsingMachineGun ? GunArt.MachineGunMuzzleOffsetCells : UsingRifle ? GunArt.RifleMuzzleOffsetCells : GunArt.MuzzleOffsetCells;

    private SpriteRenderer gunRenderer;
    private GameManager gameManager;
    private Camera mainCamera;
    private float lastShotTime = -10f;

    private static bool HasGun => UpgradeManager.Instance != null && UpgradeManager.Instance.HasGun;
    private bool Attacking => playerAttack != null && playerAttack.IsAttacking;

    public bool IsShown => playerVisual != null && IsVisible(HasGun, Attacking);

    private void Awake()
    {
        gunRenderer = GetComponent<SpriteRenderer>();
        pistolSprite = gunRenderer != null ? gunRenderer.sprite : null;
    }

    private void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
        mainCamera = Camera.main;
    }

    public Vector2 GetShotDirection()
    {
        bool left = GetAimFacing(true, out Vector2 target);
        return GetAimDirection(GripWorld(left), target, left);
    }

    public Vector3 GetShotOrigin(Vector2 direction)
    {
        bool left = GetAimFacing(true, out _);
        Vector2 muzzle = GetMuzzlePosition(GripWorld(left), direction, left, MuzzleOffsetCells);
        return new Vector3(muzzle.x, muzzle.y, transform.position.z);
    }

    public void Kick()
    {
        lastShotTime = Time.time;
    }

    private void LateUpdate()
    {
        if (gunRenderer == null)
            return;

        bool shown = IsShown;
        gunRenderer.enabled = shown;
        if (!shown)
            return;

        Sprite wanted = UsingMachineGun ? machineGunSprite : UsingRifle ? rifleSprite : pistolSprite;
        if (wanted != null && gunRenderer.sprite != wanted)
            gunRenderer.sprite = wanted;

        bool aiming = IsAiming();
        bool left = GetAimFacing(aiming, out Vector2 target);

        if (aiming)
            playerVisual.flipX = left;

        Vector2 grip = GripWorld(left);
        Vector2 dir;
        if (aiming)
        {
            dir = GetAimDirection(grip, target, left);
        }
        else
        {
            float body = playerVisual.transform.eulerAngles.z * Mathf.Deg2Rad;
            dir = new Vector2(Mathf.Cos(body), Mathf.Sin(body)) * (left ? -1f : 1f);
        }

        Vector2 position = grip - dir * (GetRecoilCells(Time.time - lastShotTime) * PixelWorld.CellSize);
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        gunRenderer.flipY = left;
    }

    private bool IsAiming()
    {
        bool isPlaying = gameManager == null || gameManager.IsPlaying();
        return ShouldAim(isPlaying, Time.timeScale, HasGun, GunAim.IsPointerOverUi(), GunAim.IsHeld(), Attacking);
    }

    private bool GetAimFacing(bool aiming, out Vector2 target)
    {
        bool hasTarget = GunAim.TryGetTarget(mainCamera, out target);
        float playerX = playerVisual.transform.position.x;
        if (!hasTarget)
            target = new Vector2(playerX + (playerVisual.flipX ? -1f : 1f), playerVisual.transform.position.y);

        return GetFacingLeft(aiming && hasTarget, target.x, playerX, playerVisual.flipX);
    }

    private Vector2 GripWorld(bool facingLeft)
    {
        return playerVisual.transform.TransformPoint(GetGripLocal(facingLeft));
    }

    public static bool IsVisible(bool hasGun, bool attacking)
    {
        return hasGun && !attacking;
    }

    public static bool ShouldAim(bool isPlaying, float timeScale, bool hasGun, bool pointerOverUi, bool held, bool attacking)
    {
        return PlayerGun.ShouldFire(isPlaying, timeScale, hasGun, pointerOverUi, held) && !attacking;
    }

    public static bool GetFacingLeft(bool aiming, float targetX, float playerX, bool currentLeft)
    {
        if (!aiming || Mathf.Approximately(targetX, playerX))
            return currentLeft;

        return targetX < playerX;
    }

    public static Vector2 GetAimDirection(Vector2 grip, Vector2 target, bool facingLeft)
    {
        Vector2 d = target - grip;
        if (facingLeft ? d.x > 0f : d.x < 0f)
            d.x = 0f;

        if (d.sqrMagnitude < 0.000001f)
            return facingLeft ? Vector2.left : Vector2.right;

        return d.normalized;
    }

    public static Vector2 GetMuzzlePosition(Vector2 grip, Vector2 direction, bool facingLeft)
    {
        return GetMuzzlePosition(grip, direction, facingLeft, GunArt.MuzzleOffsetCells);
    }

    public static Vector2 GetMuzzlePosition(Vector2 grip, Vector2 direction, bool facingLeft, Vector2 muzzleOffsetCells)
    {
        Vector2 offset = muzzleOffsetCells * PixelWorld.CellSize;
        if (facingLeft)
            offset.y = -offset.y;

        float angle = Mathf.Atan2(direction.y, direction.x);
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        return grip + new Vector2(offset.x * cos - offset.y * sin, offset.x * sin + offset.y * cos);
    }

    public static float GetRecoilCells(float sinceShot)
    {
        return sinceShot >= 0f && sinceShot < 1f / PixelFx.StepFps ? 1f : 0f;
    }

    public static Vector2 GetGripLocal(bool facingLeft)
    {
        return new Vector2(facingLeft ? -GripLocalX : GripLocalX, GripLocalY);
    }
}
