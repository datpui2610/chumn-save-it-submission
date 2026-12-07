using UnityEngine;

public class GunMagazine
{
    public const int Size = 30;
    public const int MachineGunSize = 60;
    public const float ReloadTime = 3f;

    public int Capacity { get; private set; } = Size;
    public int Rounds { get; private set; } = Size;
    public float ReloadRemaining { get; private set; }

    public bool IsReloading => ReloadRemaining > 0f;
    public float ReloadProgress => IsReloading ? 1f - ReloadRemaining / ReloadTime : 1f;

    public static int GetCapacity(int gunLevel)
    {
        return UpgradeManager.IsMachineGun(gunLevel) ? MachineGunSize : Size;
    }

    public void SetCapacity(int capacity)
    {
        if (capacity == Capacity)
            return;

        Capacity = capacity;
        Refill();
    }

    public bool TryUse()
    {
        if (IsReloading || Rounds <= 0)
            return false;

        Rounds--;
        if (Rounds == 0)
            ReloadRemaining = ReloadTime;

        return true;
    }

    public void Tick(float deltaTime)
    {
        if (!IsReloading)
            return;

        ReloadRemaining = Mathf.Max(0f, ReloadRemaining - deltaTime);
        if (!IsReloading)
            Rounds = Capacity;
    }

    public void Refill()
    {
        Rounds = Capacity;
        ReloadRemaining = 0f;
    }
}
