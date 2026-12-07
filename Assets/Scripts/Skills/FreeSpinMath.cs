using System.Collections.Generic;
using UnityEngine;

public static class FreeSpinMath
{
    public const int StripLength = 40;
    public const int WinIndex = 34;
    public const float SpinDuration = 4f;
    public const float AutoCloseDelay = 2f;

    public const float IntroDuration = 0.35f;
    public const float TotalSpinTime = IntroDuration + SpinDuration;
    public const float IntroSlideDistance = 600f;
    public const float Overshoot = 0.3f;
    public const float MaxLanding = 0.35f;
    public const float SettleStart = 0.85f;
    public const float FocusGrow = 0.18f;
    public const float ContinueDelay = 0.5f;
    public const float PunchDuration = 0.3f;

    public static float GetReelPosition(float elapsed, float duration, int winIndex, float landing)
    {
        float target = winIndex + landing;
        float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
        if (t < SettleStart)
        {
            float u = t / SettleStart;
            float inv = 1f - u;
            return (1f - inv * inv * inv) * (target + Overshoot);
        }

        float s = (t - SettleStart) / (1f - SettleStart);
        s = s * s * (3f - 2f * s);
        return Mathf.Lerp(target + Overshoot, target, s);
    }

    public static int GetCardUnderMarker(float reelPosition)
    {
        return Mathf.RoundToInt(reelPosition);
    }

    public static float GetFocusScale(float distance)
    {
        return 1f + FocusGrow * Mathf.Clamp01(1f - Mathf.Abs(distance) * 2f);
    }

    public static float GetEdgeAlpha(float xNorm)
    {
        float a = Mathf.Abs(xNorm);
        if (a <= 0.55f)
            return 1f;
        return Mathf.Lerp(1f, 0.15f, Mathf.Clamp01((a - 0.55f) / 0.45f));
    }

    public static float GetPunchScale(float sinceStart)
    {
        if (sinceStart < 0f)
            return 1f;
        float r = 1f - Mathf.Clamp01(sinceStart / PunchDuration);
        return 1f + 0.6f * r * r;
    }

    public static float GetIntroSlide(float sinceShow)
    {
        float t = Mathf.Clamp01(sinceShow / IntroDuration);
        float inv = 1f - t;
        return inv * inv * inv * IntroSlideDistance;
    }

    public static readonly ShopItemId[] Pool =
    {
        ShopItemId.Shield, ShopItemId.Bomb, ShopItemId.SlowTime, ShopItemId.Combo, ShopItemId.Lucky,
        ShopItemId.Drone, ShopItemId.Missile,
    };

    public static bool IsCandidate(ShopItemId id, int level, int maxLevel)
    {
        if (System.Array.IndexOf(Pool, id) < 0)
            return false;
        if (id == ShopItemId.Drone || id == ShopItemId.Missile)
            return level == 0;
        return level < maxLevel;
    }

    public const int AllMaxedCoins = 200;

    public static readonly ShopItemId[] FallbackPool =
    {
        ShopItemId.Drone, ShopItemId.Missile, ShopItemId.AutoRepair, ShopItemId.CoinBonus,
    };

    public static List<ShopItemId> GetCandidates(System.Func<ShopItemId, int> getLevel, System.Func<ShopItemId, int> getMaxLevel)
    {
        var result = new List<ShopItemId>();
        foreach (ShopItemId id in Pool)
            if (IsCandidate(id, getLevel(id), getMaxLevel(id)))
                result.Add(id);

        if (result.Count > 0)
            return result;

        foreach (ShopItemId id in FallbackPool)
            if (getLevel(id) < getMaxLevel(id))
                result.Add(id);

        return result;
    }

    public static bool IsRare(ShopItemId id)
    {
        return id == ShopItemId.Drone || id == ShopItemId.Missile;
    }

    public static int[] BuildStrip(int candidateCount, int winner, int length, int winIndex, System.Random random)
    {
        var strip = new int[length];
        for (int i = 0; i < length; i++)
        {
            if (candidateCount <= 1)
            {
                strip[i] = 0;
                continue;
            }

            int pick = random.Next(candidateCount);
            if (i > 0 && pick == strip[i - 1])
                pick = (pick + 1 + random.Next(candidateCount - 1)) % candidateCount;
            strip[i] = pick;
        }

        if (winIndex >= 0 && winIndex < length)
            strip[winIndex] = Mathf.Clamp(winner, 0, Mathf.Max(0, candidateCount - 1));
        return strip;
    }

    public static float GetProgress(float elapsed, float duration)
    {
        float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    public static float GetStripOffset(float progress, int winIndex, float step)
    {
        return -progress * winIndex * step;
    }

    public static int GetCardUnderMarker(float offset, float step)
    {
        return step <= 0f ? 0 : Mathf.RoundToInt(-offset / step);
    }
}
