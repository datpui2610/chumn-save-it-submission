using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance;

    [Header("Attack Damage")]
    [SerializeField] private int attackDamageLevel = 1;
    [SerializeField] private int attackDamage = 1;

    [Header("Attack Damage Upgrade")]
    [SerializeField] private int attackDamageIncrease = 1;
    [SerializeField] private int attackDamageBaseCost = 50;
    [SerializeField] private int attackDamageCostIncrease = 25;
    [SerializeField] private int maxAttackDamageLevel = 5;

    public int AttackDamageLevel =>
        attackDamageLevel;

    public int AttackDamage =>
        attackDamage + SkinBonusDamage;

    public float AttackDamageStep => attackDamageIncrease;
    public float AttackSpeedPercentPerLevel => UnityEngine.Mathf.Round(attackCooldownDecrease / UnityEngine.Mathf.Max(attackCooldownBase, 0.0001f) * 100f);
    public float MoveSpeedPercentPerLevel => UnityEngine.Mathf.Round(moveSpeedIncrease / UnityEngine.Mathf.Max(moveSpeedBase, 0.0001f) * 100f);

    public int SkinBonusDamage { get; set; }
    public float SkinMoveSpeedMultiplier { get; set; } = 1f;

    public int AttackDamageUpgradeCost
    {
        get
        {
            return
                attackDamageBaseCost +
                (attackDamageLevel - 1) *
                attackDamageCostIncrease;
        }
    }

    public bool IsAttackDamageMaxLevel
    {
        get
        {
            return
                attackDamageLevel >=
                maxAttackDamageLevel;
        }
    }

    public int MaxAttackDamageLevel =>
        maxAttackDamageLevel;

    [Header("Attack Speed")]
    [SerializeField] private int attackSpeedLevel = 1;

    [Header("Attack Speed Upgrade")]
    [SerializeField] private float attackCooldownBase = 0.25f;
    [SerializeField] private float attackCooldownDecrease = 0.03f;
    [SerializeField] private int attackSpeedBaseCost = 75;
    [SerializeField] private int attackSpeedCostIncrease = 25;
    [SerializeField] private int maxAttackSpeedLevel = 5;

    public int AttackSpeedLevel =>
        attackSpeedLevel;

    public float AttackCooldown
    {
        get
        {
            float cooldown =
                attackCooldownBase -
                (attackSpeedLevel - 1) *
                attackCooldownDecrease;

            return Mathf.Max(
                cooldown,
                0.01f
            );
        }
    }

    public int AttackSpeedUpgradeCost
    {
        get
        {
            return
                attackSpeedBaseCost +
                (attackSpeedLevel - 1) *
                attackSpeedCostIncrease;
        }
    }

    public bool IsAttackSpeedMaxLevel
    {
        get
        {
            return
                attackSpeedLevel >=
                maxAttackSpeedLevel;
        }
    }

    public int MaxAttackSpeedLevel =>
        maxAttackSpeedLevel;

    [Header("Move Speed")]
    [SerializeField] private int moveSpeedLevel = 1;

    [Header("Move Speed Upgrade")]
    [SerializeField] private float moveSpeedBase = 10f;
    [SerializeField] private float moveSpeedIncrease = 1.5f;
    [SerializeField] private int moveSpeedBaseCost = 50;
    [SerializeField] private int moveSpeedCostIncrease = 25;
    [SerializeField] private int maxMoveSpeedLevel = 5;

    public int MoveSpeedLevel =>
        moveSpeedLevel;

    public float MoveSpeed
    {
        get
        {
            return
                (moveSpeedBase +
                (moveSpeedLevel - 1) *
                moveSpeedIncrease) *
                SkinMoveSpeedMultiplier;
        }
    }

    public int MoveSpeedUpgradeCost
    {
        get
        {
            return
                moveSpeedBaseCost +
                (moveSpeedLevel - 1) *
                moveSpeedCostIncrease;
        }
    }

    public bool IsMoveSpeedMaxLevel
    {
        get
        {
            return
                moveSpeedLevel >=
                maxMoveSpeedLevel;
        }
    }

    public int MaxMoveSpeedLevel =>
        maxMoveSpeedLevel;

    [Header("Planet Repair")]
    [SerializeField] private int planetRepairAmount = 20;
    [SerializeField] private int planetRepairCost = 40;

    public int PlanetRepairAmount =>
        planetRepairAmount;

    public int PlanetRepairCost =>
        planetRepairCost;

    public const int MaxGunLevel = 4;
    public const int MachineGunLevel = 4;
    public const int MachineGunCost = 2500;
    public const int GunCostIncrease = 500;

    [Header("Gun")]
    [SerializeField] private int gunCost = 400;

    private int gunLevel;

    public int GunLevel => gunLevel;

    public bool HasGun =>
        gunLevel > 0;

    public bool IsGunMaxLevel => gunLevel >= MaxGunLevel;

    public int GunCost =>
        GetGunCost(gunLevel, gunCost);

    public int GunDamage => GetGunDamage(gunLevel);

    public int GunBulletCount => GetGunBulletCount(gunLevel);

    public static int GetGunCost(int currentLevel, int baseCost)
    {
        if (currentLevel >= MachineGunLevel - 1)
            return MachineGunCost;
        return baseCost + currentLevel * GunCostIncrease;
    }

    public const float PistolFireRate = 2.5f;
    public const float RifleFireRate = 3.5f;
    public const float MachineGunFireRate = 7f;
    public const float PistolBulletSpeed = 25f;
    public const float RifleBulletSpeed = 35f;
    public const float MachineGunBulletSpeed = 45f;

    public static int GetGunDamage(int level)
    {
        if (level <= 0) return 0;
        if (IsMachineGun(level)) return 3;
        return level >= 2 ? 2 : 1;
    }

    public static int GetGunBulletCount(int level)
    {
        return 1;
    }

    public static float GetGunFireRate(int level)
    {
        if (IsMachineGun(level)) return MachineGunFireRate;
        return level >= 3 ? RifleFireRate : PistolFireRate;
    }

    public static float GetGunBulletSpeed(int level)
    {
        if (IsMachineGun(level)) return MachineGunBulletSpeed;
        return IsRifle(level) ? RifleBulletSpeed : PistolBulletSpeed;
    }

    public static bool IsRifle(int level)
    {
        return level >= 2 && !IsMachineGun(level);
    }

    public static bool IsMachineGun(int level)
    {
        return level >= MachineGunLevel;
    }

    [Header("Purchase SFX")]
    [SerializeField] private AudioClip purchaseSFX;

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void UpgradeAttackDamage()
    {
        if (IsAttackDamageMaxLevel)
        {
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError(
                "❌ Không tìm thấy CoinManager!"
            );

            return;
        }

        int cost =
            AttackDamageUpgradeCost;

        if (!CoinManager.Instance.HasEnoughCoins(
            cost
        ))
        {
            return;
        }

        bool spent =
            CoinManager.Instance.SpendCoins(
                cost
            );

        if (!spent)
        {
            Debug.LogWarning(
                "⚠️ Không thể trừ Coin!"
            );

            return;
        }

        PlayPurchaseSFX();

        attackDamageLevel += 1;

        attackDamage +=
            attackDamageIncrease;
    }

    public void UpgradeAttackSpeed()
    {
        if (IsAttackSpeedMaxLevel)
        {
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError(
                "❌ Không tìm thấy CoinManager!"
            );

            return;
        }

        int cost =
            AttackSpeedUpgradeCost;

        if (!CoinManager.Instance.HasEnoughCoins(
            cost
        ))
        {
            return;
        }

        bool spent =
            CoinManager.Instance.SpendCoins(
                cost
            );

        if (!spent)
        {
            Debug.LogWarning(
                "⚠️ Không thể trừ Coin!"
            );

            return;
        }

        PlayPurchaseSFX();

        attackSpeedLevel += 1;
    }

    public void UpgradeMoveSpeed()
    {
        if (IsMoveSpeedMaxLevel)
        {
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError(
                "❌ Không tìm thấy CoinManager!"
            );

            return;
        }

        int cost =
            MoveSpeedUpgradeCost;

        if (!CoinManager.Instance.HasEnoughCoins(
            cost
        ))
        {
            return;
        }

        bool spent =
            CoinManager.Instance.SpendCoins(
                cost
            );

        if (!spent)
        {
            Debug.LogWarning(
                "⚠️ Không thể trừ Coin!"
            );

            return;
        }

        PlayPurchaseSFX();

        moveSpeedLevel += 1;
    }

    public void UpgradePlanetRepair()
    {
        if (CoinManager.Instance == null)
        {
            Debug.LogError(
                "❌ Không tìm thấy CoinManager!"
            );

            return;
        }

        PlanetHealth planet =
            FindAnyObjectByType<PlanetHealth>();

        if (planet == null)
        {
            Debug.LogError(
                "❌ Không tìm thấy PlanetHealth!"
            );

            return;
        }

        if (planet.CurrentHealth >=
            planet.MaxHealth)
        {
            return;
        }

        if (!CoinManager.Instance.HasEnoughCoins(
            planetRepairCost
        ))
        {
            return;
        }

        bool healed =
            planet.Heal(
                planetRepairAmount
            );

        if (!healed)
        {
            Debug.LogWarning(
                "⚠️ Planet không thể hồi HP."
            );

            return;
        }

        bool spent =
            CoinManager.Instance.SpendCoins(
                planetRepairCost
            );

        if (!spent)
        {
            Debug.LogWarning(
                "⚠️ Heal thành công nhưng không thể trừ Coin!"
            );

            return;
        }

        PlayPurchaseSFX();
    }

    public void BuyGun()
    {
        if (IsGunMaxLevel)
        {
            return;
        }

        int price =
            GunCost;

        if (CoinManager.Instance == null)
        {
            Debug.LogError(
                "❌ Không tìm thấy CoinManager!"
            );

            return;
        }

        if (!CoinManager.Instance.HasEnoughCoins(
            price
        ))
        {
            return;
        }

        bool spent =
            CoinManager.Instance.SpendCoins(
                price
            );

        if (!spent)
        {
            Debug.LogWarning(
                "⚠️ Không thể trừ Coin!"
            );

            return;
        }

        PlayPurchaseSFX();

        gunLevel++;
    }

    public void PlayPurchaseSFX()
    {
        if (purchaseSFX != null &&
            AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                purchaseSFX
            );
        }
    }

    public int GetAttackDamage()
    {
        return AttackDamage;
    }

    public int GetAttackDamageUpgradeCost()
    {
        if (IsAttackDamageMaxLevel)
            return 0;

        return AttackDamageUpgradeCost;
    }

    public float GetAttackCooldown()
    {
        return AttackCooldown;
    }

    public int GetAttackSpeedUpgradeCost()
    {
        if (IsAttackSpeedMaxLevel)
            return 0;

        return AttackSpeedUpgradeCost;
    }

    public float GetMoveSpeed()
    {
        return MoveSpeed;
    }

    public int GetMoveSpeedUpgradeCost()
    {
        if (IsMoveSpeedMaxLevel)
            return 0;

        return MoveSpeedUpgradeCost;
    }

    public void WriteSnapshot(RunCarryOver.Snapshot snapshot)
    {
        snapshot.attackDamageLevel = attackDamageLevel;
        snapshot.attackDamage = attackDamage;
        snapshot.attackSpeedLevel = attackSpeedLevel;
        snapshot.moveSpeedLevel = moveSpeedLevel;
        snapshot.gunLevel = gunLevel;
    }

    public void ReadSnapshot(RunCarryOver.Snapshot snapshot)
    {
        attackDamageLevel = Mathf.Clamp(snapshot.attackDamageLevel, 1, maxAttackDamageLevel);
        attackDamage = Mathf.Max(1, snapshot.attackDamage);
        attackSpeedLevel = Mathf.Clamp(snapshot.attackSpeedLevel, 1, maxAttackSpeedLevel);
        moveSpeedLevel = Mathf.Clamp(snapshot.moveSpeedLevel, 1, maxMoveSpeedLevel);
        gunLevel = Mathf.Clamp(snapshot.gunLevel, 0, MaxGunLevel);
    }

    public bool CanGrantFreeLevel(ShopUpgradeUI.UpgradeType type)
    {
        switch (type)
        {
            case ShopUpgradeUI.UpgradeType.AttackDamage: return !IsAttackDamageMaxLevel;
            case ShopUpgradeUI.UpgradeType.AttackSpeed: return !IsAttackSpeedMaxLevel;
            case ShopUpgradeUI.UpgradeType.MoveSpeed: return !IsMoveSpeedMaxLevel;
            case ShopUpgradeUI.UpgradeType.Gun: return !IsGunMaxLevel;
            default: return false;
        }
    }

    public bool TryGrantFreeLevel(ShopUpgradeUI.UpgradeType type)
    {
        if (!CanGrantFreeLevel(type))
            return false;

        switch (type)
        {
            case ShopUpgradeUI.UpgradeType.AttackDamage:
                attackDamageLevel += 1;
                attackDamage += attackDamageIncrease;
                break;
            case ShopUpgradeUI.UpgradeType.AttackSpeed:
                attackSpeedLevel += 1;
                break;
            case ShopUpgradeUI.UpgradeType.MoveSpeed:
                moveSpeedLevel += 1;
                break;
            case ShopUpgradeUI.UpgradeType.Gun:
                gunLevel++;
                break;
        }
        return true;
    }

    public void ResetUpgrades()
    {
        attackDamageLevel = 1;
        attackDamage = 1;

        attackSpeedLevel = 1;

        moveSpeedLevel = 1;

        gunLevel = 0;
    }
}
