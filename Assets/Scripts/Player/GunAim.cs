using UnityEngine;
using UnityEngine.EventSystems;

public static class GunAim
{
    private static bool overrideActive;
    private static bool overrideHeld;
    private static Vector2 overrideTarget;
    private static bool heldOnlyOverride;
    private static Vector2? overridePointer;

    private static int cachedFrame = -1;
    private static bool cachedHasAuto;
    private static Vector2 cachedAuto;

    public static bool IsHeld()
    {
        if (overrideActive || heldOnlyOverride)
            return overrideHeld;
        return Input.GetMouseButton(PlayerGun.FireMouseButton);
    }

    public static bool IsPointerOverUi()
    {
        return !overrideActive &&
               !heldOnlyOverride &&
               EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject();
    }

    public static bool TryGetTarget(Camera cam, out Vector2 target)
    {
        if (overrideActive)
        {
            target = overrideTarget;
            return true;
        }

        bool hasPointer = TryGetPointer(cam, out Vector2 pointer);
        if (TryGetAutoTarget(hasPointer, pointer, out target))
            return true;

        target = pointer;
        return hasPointer;
    }

    private static bool TryGetPointer(Camera cam, out Vector2 pointer)
    {
        pointer = Vector2.zero;
        if (heldOnlyOverride)
        {
            pointer = overridePointer ?? Vector2.zero;
            return overridePointer.HasValue;
        }

        if (cam == null)
            return false;

        pointer = cam.ScreenToWorldPoint(Input.mousePosition);
        return true;
    }

    public static Vector2 GetLeadPoint(Vector2 from, Vector2 target, Vector2 targetVelocity, float bulletSpeed)
    {
        if (bulletSpeed <= 0f)
            return target;

        float time = Vector2.Distance(from, target) / bulletSpeed;
        return target + targetVelocity * time;
    }

    private static bool TryGetAutoTarget(bool hasPointer, Vector2 pointer, out Vector2 target)
    {
        if (cachedFrame != Time.frameCount)
        {
            cachedFrame = Time.frameCount;
            cachedHasAuto = false;

            MeteorHealth meteor = hasPointer ? AutoTarget.FindUnderPointer(pointer) : null;
            if (meteor == null)
                meteor = AutoTarget.FindLowestOnScreen();
            PlayerMovement player = meteor != null ? Object.FindAnyObjectByType<PlayerMovement>() : null;
            if (meteor != null && player != null)
            {
                Rigidbody2D body = meteor.GetComponent<Rigidbody2D>();
                Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
                int level = UpgradeManager.Instance != null ? UpgradeManager.Instance.GunLevel : 1;
                cachedAuto = GetLeadPoint(player.transform.position, meteor.transform.position, velocity, UpgradeManager.GetGunBulletSpeed(level));
                cachedHasAuto = true;
            }
        }

        target = cachedAuto;
        return cachedHasAuto;
    }

    public static void SetOverride(Vector2 target, bool held)
    {
        overrideActive = true;
        overrideTarget = target;
        overrideHeld = held;
    }

    public static void SetHeldOverride(bool held, Vector2? pointer = null)
    {
        overridePointer = pointer;
        heldOnlyOverride = true;
        overrideHeld = held;
    }

    public static void ClearOverride()
    {
        overrideActive = false;
        heldOnlyOverride = false;
        overridePointer = null;
        overrideHeld = false;
        overrideTarget = Vector2.zero;
    }
}
