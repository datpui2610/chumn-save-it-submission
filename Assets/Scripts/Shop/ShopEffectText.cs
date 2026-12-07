using System.Globalization;

public static class ShopEffectText
{
    public static int NextLevel(int level, int maxLevel)
    {
        int max = maxLevel < 1 ? 1 : maxLevel;
        int next = level + 1;
        return next > max ? max : next;
    }

    public static string FormatNumber(float value)
    {
        string s = value.ToString("0.#", CultureInfo.InvariantCulture);
        return Loc.Current == GameLanguage.Vietnamese ? s.Replace('.', ',') : s;
    }

    public static string ForItem(ShopItemId id, int level, int maxLevel)
    {
        int next = NextLevel(level, maxLevel);
        switch (id)
        {
            case ShopItemId.Shield:
                return Loc.Format("shop.effect.shield", FormatNumber(ShieldSkill.GetDuration(next)), FormatNumber(ShieldSkill.GetCooldown(next)));
            case ShopItemId.AutoRepair:
                return Loc.Format("shop.effect.autorepair", FormatNumber(ShipPassives.GetAutoRepairAmount(1)));
            case ShopItemId.CoinBonus:
                return Loc.Format("shop.effect.coinbonus", FormatNumber((ShipPassives.GetCoinMultiplier(1) - 1f) * 100f));
            case ShopItemId.Bomb:
                return Loc.Format("shop.effect.bomb", FormatNumber(BombSkill.GetCooldown(next)));
            case ShopItemId.SlowTime:
                return Loc.Format("shop.effect.slowtime", FormatNumber(SlowTimeSkill.GetDuration(next)));
            case ShopItemId.Drone:
                return Loc.Format("shop.effect.drone", FormatNumber(DroneSkill.GetFireInterval(next)));
            case ShopItemId.Missile:
                return Loc.Format("shop.effect.missile", FormatNumber(MissileSkill.GetLaunchInterval(next)));
            case ShopItemId.Combo:
                return Loc.Format("shop.effect.combo", FormatNumber(ComboTracker.GetMultiplier(int.MaxValue, next)));
            case ShopItemId.Lucky:
                return Loc.Format("shop.effect.lucky", FormatNumber(ItemDropper.GetDropChance(next) * 100f));
            default:
                return "";
        }
    }

    public static string ForUpgradeStep(ShopUpgradeUI.UpgradeType type, float step)
    {
        switch (type)
        {
            case ShopUpgradeUI.UpgradeType.AttackDamage: return Loc.Format("shop.effect.attackdamage", FormatNumber(step));
            case ShopUpgradeUI.UpgradeType.AttackSpeed: return Loc.Format("shop.effect.attackspeed", FormatNumber(step));
            case ShopUpgradeUI.UpgradeType.MoveSpeed: return Loc.Format("shop.effect.movespeed", FormatNumber(step));
            case ShopUpgradeUI.UpgradeType.PlanetRepair: return Loc.Format("shop.effect.planetrepair", FormatNumber(step));
            default: return "";
        }
    }

    public static string ForGun(int gunLevel)
    {
        switch (NextLevel(gunLevel, UpgradeManager.MaxGunLevel))
        {
            case 1: return Loc.Get("shop.effect.gun1");
            case 2: return Loc.Get("shop.effect.gun2");
            case 3: return Loc.Get("shop.effect.gun3");
            default: return Loc.Get("shop.effect.gun4");
        }
    }

    public static string ForUpgrade(ShopUpgradeUI.UpgradeType type, UpgradeManager upgrades)
    {
        if (upgrades == null)
            return "";

        switch (type)
        {
            case ShopUpgradeUI.UpgradeType.Gun: return ForGun(upgrades.GunLevel);
            case ShopUpgradeUI.UpgradeType.AttackDamage: return ForUpgradeStep(type, upgrades.AttackDamageStep);
            case ShopUpgradeUI.UpgradeType.AttackSpeed: return ForUpgradeStep(type, upgrades.AttackSpeedPercentPerLevel);
            case ShopUpgradeUI.UpgradeType.MoveSpeed: return ForUpgradeStep(type, upgrades.MoveSpeedPercentPerLevel);
            case ShopUpgradeUI.UpgradeType.PlanetRepair: return ForUpgradeStep(type, upgrades.PlanetRepairAmount);
            default: return "";
        }
    }
}
