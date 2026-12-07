using System;
using UnityEngine;

public enum ShopItemId
{
    Shield,
    AutoRepair,
    CoinBonus,
    Bomb,
    SlowTime,
    Drone,
    Missile,
    Combo,
    Lucky
}

[Serializable]
public class ShopItemDef
{
    public ShopItemId id;
    public string displayName;
    [TextArea] public string description;
    public int maxLevel = 3;
    public int baseCost;
    public int costIncrease;
}

public class ShopCatalog : MonoBehaviour
{
    public static ShopCatalog Instance { get; private set; }

    [SerializeField] private ShopItemDef[] items = CreateDefaultItems();

    private int[] levels;

    public event Action<ShopItemId, int> OnPurchased;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        levels = new int[Enum.GetValues(typeof(ShopItemId)).Length];
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static ShopItemDef[] CreateDefaultItems()
    {
        return new[]
        {
            new ShopItemDef
            {
                id = ShopItemId.Shield,
                displayName = "SHIELD (Q)",
                description = "Press Q to shield the ship",
                maxLevel = 3,
                baseCost = 120,
                costIncrease = 40
            },
            new ShopItemDef
            {
                id = ShopItemId.AutoRepair,
                displayName = "AUTO REPAIR",
                description = "Repairs ship each wave",
                maxLevel = 3,
                baseCost = 60,
                costIncrease = 30
            },
            new ShopItemDef
            {
                id = ShopItemId.CoinBonus,
                displayName = "COIN BONUS",
                description = "More coins from meteors",
                maxLevel = 3,
                baseCost = 80,
                costIncrease = 40
            },
            new ShopItemDef
            {
                id = ShopItemId.Bomb,
                displayName = "BOMB (E)",
                description = "Press E to clear meteors",
                maxLevel = 3,
                baseCost = 150,
                costIncrease = 50
            },
            new ShopItemDef
            {
                id = ShopItemId.SlowTime,
                displayName = "SLOW TIME (R)",
                description = "Press R to slow meteors",
                maxLevel = 3,
                baseCost = 130,
                costIncrease = 40
            },
            new ShopItemDef
            {
                id = ShopItemId.Drone,
                displayName = "DRONE",
                description = "Shoots meteors by itself",
                maxLevel = 3,
                baseCost = 200,
                costIncrease = 100
            },
            new ShopItemDef
            {
                id = ShopItemId.Missile,
                displayName = "MISSILE",
                description = "Launches homing missiles",
                maxLevel = 3,
                baseCost = 180,
                costIncrease = 80
            },
            new ShopItemDef
            {
                id = ShopItemId.Combo,
                displayName = "COMBO",
                description = "Chain kills for more coins",
                maxLevel = 3,
                baseCost = 100,
                costIncrease = 50
            },
            new ShopItemDef
            {
                id = ShopItemId.Lucky,
                displayName = "LUCKY",
                description = "Meteors may drop items",
                maxLevel = 3,
                baseCost = 120,
                costIncrease = 60
            }
        };
    }

    public static int GetCost(int baseCost, int costIncrease, int currentLevel)
    {
        return baseCost + currentLevel * costIncrease;
    }

    public static bool CanBuy(int level, int maxLevel, int coins, int cost)
    {
        return level < maxLevel && coins >= cost;
    }

    private static ShopItemDef[] codeDefaults;

    public ShopItemDef GetDef(ShopItemId id)
    {
        if (items != null)
        {
            foreach (ShopItemDef def in items)
            {
                if (def != null && def.id == id)
                    return def;
            }
        }

        if (codeDefaults == null)
            codeDefaults = CreateDefaultItems();

        return Array.Find(codeDefaults, def => def.id == id);
    }

    public int GetLevel(ShopItemId id)
    {
        return levels != null ? levels[(int)id] : 0;
    }

    public int GetMaxLevel(ShopItemId id)
    {
        ShopItemDef def = GetDef(id);
        return def != null ? def.maxLevel : 0;
    }

    public bool IsMaxLevel(ShopItemId id)
    {
        return GetLevel(id) >= GetMaxLevel(id);
    }

    public int GetNextCost(ShopItemId id)
    {
        ShopItemDef def = GetDef(id);
        return def != null ? GetCost(def.baseCost, def.costIncrease, GetLevel(id)) : 0;
    }

    public int[] GetLevels()
    {
        return levels != null ? (int[])levels.Clone() : new int[0];
    }

    public void SetLevels(int[] values)
    {
        if (levels == null || values == null)
            return;

        for (int i = 0; i < levels.Length && i < values.Length; i++)
        {
            ShopItemDef def = GetDef((ShopItemId)i);
            int max = def != null ? def.maxLevel : 0;
            levels[i] = Mathf.Clamp(values[i], 0, max);
        }
    }

    public bool TryGrantFreeLevel(ShopItemId id)
    {
        if (levels == null || GetDef(id) == null || IsMaxLevel(id))
            return false;

        int level = GetLevel(id) + 1;
        levels[(int)id] = level;
        OnPurchased?.Invoke(id, level);
        return true;
    }

    public bool TryBuy(ShopItemId id)
    {
        ShopItemDef def = GetDef(id);

        if (def == null || levels == null || CoinManager.Instance == null)
            return false;

        int level = GetLevel(id);
        int cost = GetCost(def.baseCost, def.costIncrease, level);

        if (!CanBuy(level, def.maxLevel, CoinManager.Instance.CurrentCoins, cost))
            return false;

        if (!CoinManager.Instance.SpendCoins(cost))
            return false;

        levels[(int)id] = level + 1;

        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.PlayPurchaseSFX();
        }

        OnPurchased?.Invoke(id, level + 1);
        return true;
    }
}
