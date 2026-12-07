using System.Collections.Generic;
using UnityEngine;

public class ItemDropper : MonoBehaviour
{
    public const int MaxItems = 3;
    public const float MinX = -14f;
    public const float MaxX = 14f;
    public const int RepairAmount = 10;
    public static string DoubleCoinText => Loc.Get("float.doublecoin");
    public static string RepairText => Loc.Format("float.heal", RepairAmount);

    private static readonly Color DoubleCoinTextColor = new Color(1f, 0.85f, 0.2f, 1f);
    private static readonly Color RepairTextColor = new Color(0.4f, 1f, 0.5f, 1f);
    private const float PickupTextHeight = 1.5f;

    public static ItemDropper Instance { get; private set; }

    [SerializeField] private Sprite doubleCoinSprite;
    [SerializeField] private Sprite repairSprite;
    [SerializeField] private AudioClip pickupSFX;

    public float ChanceOverride { get; set; } = -1f;

    public int AliveCount => items.Count;

    private readonly List<PickupItem> items = new List<PickupItem>();
    private WaveManager waveManager;
    private MeteorSpawner spawner;
    private PlanetHealth planetHealth;

    public static float GetDropChance(int level)
    {
        switch (Mathf.Clamp(level, 0, 3))
        {
            case 1: return 0.04f;
            case 2: return 0.07f;
            case 3: return 0.10f;
            default: return 0f;
        }
    }

    public static bool CanDrop(int alive)
    {
        return alive < MaxItems;
    }

    public static PickupType PickType(float roll)
    {
        return roll < 0.5f ? PickupType.DoubleCoin : PickupType.Repair;
    }

    public static float ClampX(float x)
    {
        return Mathf.Clamp(x, MinX, MaxX);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        MeteorHealth.OnAnyKilled += HandleKilled;
    }

    private void OnDisable()
    {
        MeteorHealth.OnAnyKilled -= HandleKilled;
    }

    private void Start()
    {
        waveManager = FindAnyObjectByType<WaveManager>();
        if (waveManager != null)
        {
            waveManager.OnWaveEnded += ClearAll;
        }
    }

    private void OnDestroy()
    {
        if (waveManager != null)
        {
            waveManager.OnWaveEnded -= ClearAll;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandleKilled(MeteorHealth meteor)
    {
        int level = ShopCatalog.Instance != null ? ShopCatalog.Instance.GetLevel(ShopItemId.Lucky) : 0;
        if (level <= 0 || meteor == null)
            return;

        float chance = meteor.IsBoss ? 1f : ChanceOverride >= 0f ? ChanceOverride : GetDropChance(level);
        if (Random.value >= chance || !CanDrop(AliveCount))
            return;

        if (spawner == null)
            spawner = FindAnyObjectByType<MeteorSpawner>();

        float groundY = spawner != null ? spawner.ImpactY : meteor.transform.position.y;
        PickupType type = PickType(Random.value);
        Vector2 position = new Vector2(ClampX(meteor.transform.position.x), meteor.transform.position.y);

        items.Add(PickupItem.Spawn(type, position, groundY, type == PickupType.DoubleCoin ? doubleCoinSprite : repairSprite, this));
    }

    public void Apply(PickupType type, Vector3 position)
    {
        if (type == PickupType.DoubleCoin)
        {
            if (CoinDoubler.Instance != null)
                CoinDoubler.Instance.Activate();

            FloatingText.Spawn(DoubleCoinText, position + Vector3.up * PickupTextHeight, DoubleCoinTextColor);
        }
        else
        {
            if (planetHealth == null)
                planetHealth = FindAnyObjectByType<PlanetHealth>();

            if (planetHealth != null)
                planetHealth.Heal(RepairAmount);

            FloatingText.Spawn(RepairText, position + Vector3.up * PickupTextHeight, RepairTextColor);
        }

        if (AudioManager.Instance != null && pickupSFX != null)
            AudioManager.Instance.PlaySFX(pickupSFX);
    }

    public void ClearAll()
    {
        foreach (PickupItem item in items.ToArray())
        {
            if (item != null)
                Destroy(item.gameObject);
        }

        items.Clear();
    }

    public void Forget(PickupItem item)
    {
        items.Remove(item);
    }
}
