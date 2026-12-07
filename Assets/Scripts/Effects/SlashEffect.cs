using UnityEngine;

public class SlashEffect : MonoBehaviour
{
    private const int SortingOrder = 12;
    private const float SweepAngle = 40f;
    private const float RandomTilt = 15f;
    private const float HoldPortion = 0.4f;

    private static Sprite cachedSprite;

    public static Sprite CrescentSprite => GetSprite();

    private SpriteRenderer spriteRenderer;
    private Color startColor;
    private float size;
    private float duration;
    private float baseAngle;
    private float timer = 0f;
    private float shownStep = -1f;
    private Sprite stepSprite;

    public static GameObject Spawn(
        Vector3 position,
        Vector2 direction,
        Color color,
        float slashSize,
        float slashDuration
    )
    {
        GameObject go =
            new GameObject("SlashEffect");

        position.z = 0f;
        go.transform.position = position;

        SpriteRenderer sr =
            go.AddComponent<SpriteRenderer>();

        sr.color = color;
        sr.sortingOrder = SortingOrder;

        SlashEffect slash =
            go.AddComponent<SlashEffect>();

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector2.right;
        }

        slash.spriteRenderer = sr;
        slash.startColor = color;
        slash.size = slashSize;
        slash.duration = Mathf.Max(slashDuration, 0.01f);
        slash.baseAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg +
            Random.Range(-RandomTilt, RandomTilt);

        slash.Apply(0f);

        return go;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        float t =
            timer / duration;

        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        Apply(t);
    }

    private void Apply(float t)
    {
        float step = PixelFx.StepTime(t * duration, PixelFx.StepFps) / duration;
        if (Mathf.Approximately(step, shownStep))
            return;

        shownStep = step;

        float angle = baseAngle + Mathf.Lerp(-SweepAngle * 0.5f, SweepAngle * 0.5f, step);
        int cells = PixelFx.CellsFor(size * Mathf.Lerp(0.7f, 1.1f, step));

        if (stepSprite != null)
        {
            Destroy(stepSprite.texture);
            Destroy(stepSprite);
        }

        stepSprite = PixelFx.CreateSprite(PixelFx.RasterizeCrescent(cells, angle, 4), cells, cells, "PixelSlash");
        spriteRenderer.sprite = stepSprite;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        float fade =
            step < HoldPortion
                ? 1f
                : 1f - (step - HoldPortion) / (1f - HoldPortion);

        Color c = startColor;
        c.a = startColor.a * PixelFx.QuantizeAlpha(fade, 4);
        spriteRenderer.color = c;
    }

    private void OnDestroy()
    {
        if (stepSprite != null)
        {
            Destroy(stepSprite.texture);
            Destroy(stepSprite);
        }
    }

    private static Sprite GetSprite()
    {
        if (cachedSprite != null)
            return cachedSprite;

        const int res = 64;
        const float outerRadius = 0.48f;
        const float innerRadius = 0.42f;
        const float innerOffset = 0.2f;
        const float edgeSoftness = 0.04f;

        Texture2D tex =
            new Texture2D(res, res, TextureFormat.RGBA32, false);

        Vector2 center = new Vector2(0.5f, 0.5f);
        Vector2 innerCenter = center + new Vector2(innerOffset, 0f);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / res, (y + 0.5f) / res);

                float insideOuter =
                    Mathf.Clamp01((outerRadius - Vector2.Distance(p, center)) / edgeSoftness);

                float outsideInner =
                    Mathf.Clamp01((Vector2.Distance(p, innerCenter) - innerRadius) / edgeSoftness);

                float tipFade =
                    Mathf.Clamp01((0.75f - p.x) / 0.5f);

                float a = insideOuter * outsideInner * tipFade;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();

        cachedSprite =
            Sprite.Create(
                tex,
                new Rect(0, 0, res, res),
                new Vector2(0.5f, 0.5f),
                res
            );

        return cachedSprite;
    }
}
