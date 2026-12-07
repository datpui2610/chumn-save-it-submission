using UnityEngine;

public class SkinPerkRunner : MonoBehaviour
{
    private static readonly Color PerkTextColor = new Color(1f, 0.85f, 0.3f);
    private const float TextFontSize = 7f;
    private const float TextHeightAboveShip = 4f;

    private SkinPerk chumnPerk;
    private SkinPerk shipPerk;
    private WaveManager waves;
    private int baseMaxHealth = -1;

    public SkinPerk ChumnPerk => chumnPerk;
    public SkinPerk ShipPerk => shipPerk;

    public void Configure(SkinSettings chumn, SkinSettings ship)
    {
        chumnPerk = SkinPerks.For(chumn != null ? chumn.skinId : null);
        shipPerk = SkinPerks.For(ship != null ? ship.skinId : null);

        UpgradeManager upgrades = UpgradeManager.Instance;
        if (upgrades != null)
        {
            upgrades.SkinMoveSpeedMultiplier = chumnPerk == SkinPerk.MoveSpeed ? SkinPerks.MoveSpeedMultiplier : 1f;
            upgrades.SkinBonusDamage = chumnPerk == SkinPerk.SlashDamage ? SkinPerks.SlashBonus : 0;
            if (chumnPerk == SkinPerk.StartWithGun && !upgrades.HasGun)
                upgrades.TryGrantFreeLevel(ShopUpgradeUI.UpgradeType.Gun);
        }

        PlanetHealth planet = FindAnyObjectByType<PlanetHealth>();
        if (planet != null)
        {
            if (baseMaxHealth < 0)
                baseMaxHealth = planet.MaxHealth;

            int wanted = baseMaxHealth + (shipPerk == SkinPerk.ShipExtraHealth ? SkinPerks.ExtraShipHealth : 0);
            if (planet.MaxHealth != wanted)
                planet.SetMaxHealth(wanted);
        }

        Listen();
    }

    private void OnEnable()
    {
        Listen();
    }

    private void OnDisable()
    {
        if (waves != null)
            waves.OnWaveCleared -= HandleWaveCleared;
        waves = null;
    }

    private void Listen()
    {
        if (waves != null || !isActiveAndEnabled)
            return;

        waves = FindAnyObjectByType<WaveManager>();
        if (waves != null)
            waves.OnWaveCleared += HandleWaveCleared;
    }

    private void HandleWaveCleared(int wave)
    {
        if (shipPerk == SkinPerk.CoinsPerWave && CoinManager.Instance != null)
        {
            CoinManager.Instance.AddCoins(SkinPerks.CoinsPerWave);
            ShowText("+" + SkinPerks.CoinsPerWave);
        }

        if (shipPerk == SkinPerk.FreeUpgradeEvery5 && SkinPerks.IsFreeUpgradeWave(wave))
            SpinForFreeSkill();
    }

    private void SpinForFreeSkill()
    {
        ShopCatalog catalog = ShopCatalog.Instance;
        if (catalog == null)
            return;

        var candidates = FreeSpinMath.GetCandidates(catalog.GetLevel, catalog.GetMaxLevel);
        if (candidates.Count == 0)
        {
            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.AddCoins(FreeSpinMath.AllMaxedCoins);
                ShowText("+" + FreeSpinMath.AllMaxedCoins);
            }
            return;
        }

        bool[] all = new bool[candidates.Count];
        for (int i = 0; i < all.Length; i++) all[i] = true;
        int winner = SkinPerks.PickFreeUpgrade(all, Random.value);
        ShopItemId won = candidates[winner];
        if (!catalog.TryGrantFreeLevel(won))
            return;

        FreeSpinScreen screen = FindAnyObjectByType<FreeSpinScreen>();
        if (screen != null)
        {
            screen.Show(candidates.ToArray(), winner);
        }
        else
        {
            string key = "shop.item." + won.ToString().ToLowerInvariant() + ".name";
            ShowText(Loc.Format("perk.free_upgrade", Loc.Get(key)));
        }
    }

    private static void ShowText(string text)
    {
        GameObject ship = GameObject.Find("AirplaneVisual");
        Vector3 position = ship != null ? ship.transform.position : Vector3.zero;
        FloatingText.Spawn(text, position + Vector3.up * TextHeightAboveShip, PerkTextColor, TextFontSize);
    }
}
