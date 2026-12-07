using UnityEngine;

public class FlashEffect : MonoBehaviour
{
    private const int SortingOrder = 7;

    private static Sprite cachedSprite;

    private SpriteRenderer spriteRenderer;
    private Color startColor;
    private float size;
    private float duration;
    private float timer = 0f;

    public static void Spawn(
        Vector3 position,
        Color color,
        float flashSize,
        float flashDuration
    )
    {
        GameObject go =
            new GameObject("FlashEffect");

        position.z = 0f;
        go.transform.position = position;

        SpriteRenderer sr =
            go.AddComponent<SpriteRenderer>();

        sr.sprite = PixelFx.Disc(DiscRadius(flashSize * 0.5f));
        sr.color = color;
        sr.sortingOrder = SortingOrder;

        FlashEffect flash =
            go.AddComponent<FlashEffect>();

        flash.spriteRenderer = sr;
        flash.startColor = color;
        flash.size = flashSize;
        flash.duration = Mathf.Max(flashDuration, 0.01f);

        go.transform.localScale = Vector3.one;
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

        float step = PixelFx.StepTime(t * duration, PixelFx.StepFps) / duration;
        spriteRenderer.sprite = PixelFx.Disc(DiscRadius(size * Mathf.Lerp(0.5f, 1f, step)));

        Color c = startColor;
        c.a = startColor.a * PixelFx.QuantizeAlpha(1f - step, 4);
        spriteRenderer.color = c;
    }

    private static int DiscRadius(float diameter)
    {
        return Mathf.Max(0, Mathf.RoundToInt((PixelFx.CellsFor(diameter) - 1) * 0.5f));
    }

    private static Sprite GetSprite()
    {
        if (cachedSprite != null)
            return cachedSprite;

        const int res = 32;

        Texture2D tex =
            new Texture2D(res, res, TextureFormat.RGBA32, false);

        float half = res / 2f;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d =
                    Vector2.Distance(
                        new Vector2(x + 0.5f, y + 0.5f),
                        new Vector2(half, half)
                    ) / half;

                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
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
