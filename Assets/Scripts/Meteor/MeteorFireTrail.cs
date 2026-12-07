using UnityEngine;

public static class MeteorFireTrail
{
    public const float TrailTime = 0.35f;
    public const float WidthOfSprite = 0.5f;
    public const float BossWidthMultiplier = 2f;

    private static readonly Color HeadColor = new Color(1f, 0.6f, 0.2f, 0.8f);
    private static readonly Color TailColor = new Color(1f, 0.2f, 0.1f, 0f);

    public static PixelEmberTrail Attach(GameObject meteor, Material material, bool isBoss)
    {
        if (meteor == null)
            return null;

        SpriteRenderer sprite = meteor.GetComponent<SpriteRenderer>();
        float spriteWidth = sprite != null ? sprite.bounds.size.x : 1f;
        int order = sprite != null ? sprite.sortingOrder - 1 : -1;

        PixelEmberTrail trail = meteor.GetComponent<PixelEmberTrail>();
        if (trail == null)
            trail = meteor.AddComponent<PixelEmberTrail>();

        trail.Configure(HeadColor, TailColor, spriteWidth * WidthOfSprite * (isBoss ? BossWidthMultiplier : 1f), TrailTime, order);
        return trail;
    }
}
