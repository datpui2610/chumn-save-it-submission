using UnityEngine;

public class ScreenOverlay : MonoBehaviour
{
    private const int SortingOrder = 8;
    private const float CoverMargin = 1.2f;

    private static Sprite cachedSprite;

    private SpriteRenderer spriteRenderer;
    private Color color;
    private float alpha;
    private float targetAlpha;
    private float fadeSpeed;
    private bool destroyWhenClear;

    public static ScreenOverlay Create(string name, Color color)
    {
        GameObject go = new GameObject(name);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSprite();
        sr.sortingOrder = SortingOrder;

        ScreenOverlay overlay = go.AddComponent<ScreenOverlay>();
        overlay.spriteRenderer = sr;
        overlay.color = color;
        overlay.SetAlpha(0f);
        overlay.FitToCamera();

        return overlay;
    }

    public static void Flash(string name, Color color, float duration)
    {
        ScreenOverlay overlay = Create(name, color);
        overlay.SetAlpha(color.a);
        overlay.destroyWhenClear = true;
        overlay.FadeTo(0f, duration);
    }

    public void FadeTo(float target, float duration)
    {
        targetAlpha = target;
        fadeSpeed = Mathf.Abs(target - alpha) / Mathf.Max(duration, 0.01f);
    }

    public static Vector2 GetCoverSize(float orthographicSize, float aspect)
    {
        float height = 2f * orthographicSize * CoverMargin;
        return new Vector2(height * aspect, height);
    }

    private void Update()
    {
        SetAlpha(Mathf.MoveTowards(alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime));
        FitToCamera();

        if (destroyWhenClear && alpha <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void SetAlpha(float value)
    {
        alpha = value;

        Color c = color;
        c.a = PixelFx.QuantizeAlpha(value, 6);
        spriteRenderer.color = c;
        spriteRenderer.enabled = value > 0f;
    }

    private void FitToCamera()
    {
        Camera view = Camera.main;
        if (view == null)
            return;

        Vector3 position = view.transform.position;
        position.z = 0f;
        transform.position = position;

        Vector2 cover = GetCoverSize(view.orthographicSize, view.aspect);
        transform.localScale = new Vector3(cover.x, cover.y, 1f);
    }

    private static Sprite GetSprite()
    {
        if (cachedSprite != null)
            return cachedSprite;

        Texture2D white = Texture2D.whiteTexture;

        cachedSprite =
            Sprite.Create(
                white,
                new Rect(0f, 0f, white.width, white.height),
                new Vector2(0.5f, 0.5f),
                white.width
            );

        return cachedSprite;
    }
}
