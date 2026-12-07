using UnityEngine;

public static class AutoTarget
{
    public const float PointerMargin = 0.5f;

    public static bool IsUnderPointer(Vector2 center, float radius, Vector2 pointer)
    {
        return Vector2.Distance(center, pointer) <= radius + PointerMargin;
    }

    public static MeteorHealth FindUnderPointer(Vector2 pointer)
    {
        MeteorHealth best = null;
        float bestDistance = float.MaxValue;

        foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
        {
            Vector2 position = meteor.transform.position;

            if (meteor.CurrentHealth <= 0 || !IsUnderPointer(position, ShieldSkill.GetMeteorRadius(meteor), pointer))
                continue;

            if (meteor.IsBoss)
                return meteor;

            float distance = Vector2.Distance(position, pointer);
            if (distance >= bestDistance)
                continue;

            best = meteor;
            bestDistance = distance;
        }

        return best;
    }

    public static MeteorHealth FindLowestOnScreen()
    {
        Camera view = Camera.main;
        if (view == null)
            return null;

        Vector2 center = view.transform.position;
        var halfSize = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);

        MeteorHealth lowest = null;
        float lowestY = float.MaxValue;

        foreach (MeteorHealth meteor in Object.FindObjectsByType<MeteorHealth>())
        {
            Vector2 position = meteor.transform.position;

            if (position.y >= lowestY || meteor.CurrentHealth <= 0)
                continue;

            if (!BombSkill.IsOnScreen(position, ShieldSkill.GetMeteorRadius(meteor), center, halfSize))
                continue;

            lowest = meteor;
            lowestY = position.y;
        }

        return lowest;
    }
}
