using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class BackgroundManager : MonoBehaviour
{
    public const int TileCount = 2;

    [Header("Background")]
    [FormerlySerializedAs("background1")]
    [SerializeField] private SpriteRenderer background;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1f;

    public static readonly Color DefaultTint = new Color(0.58f, 0.6f, 0.7f, 1f);

    [Header("Tint")]
    [SerializeField] private Color tint = DefaultTint;

    public Color Tint => tint;
    public SpriteRenderer Background => background;

    private Camera mainCamera;
    private Vector3 baseScale;
    private float fittedAspect = -1f;
    private float fittedSize = -1f;
    private float offsetY;
    private bool baseScaleReady;
    private float offset;

    private void Awake()
    {
        Camera cam = Camera.main;
        if (cam != null && background != null)
            offsetY = background.transform.position.y - cam.transform.position.y;
    }

    private void Start()
    {
        if (background != null) background.color = tint;

        mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("BackgroundManager: Không tìm thấy Main Camera!");
            return;
        }

        if (background == null)
        {
            Debug.LogError("BackgroundManager: Chưa gán Background!");
            return;
        }

        CaptureBaseScale();
        FitToCamera();

        offset = WrapOffset(TileWidth * 0.5f, TileWidth);
        ApplyOffset();
    }

    private void CaptureBaseScale()
    {
        if (baseScaleReady || background == null)
            return;

        baseScaleReady = true;
        baseScale = background.transform.localScale;
    }

    public void ApplyLook(Sprite sprite, Color newTint)
    {
        tint = newTint;

        if (background == null)
            return;

        if (sprite != null && background.sprite != sprite)
        {
            CaptureBaseScale();

            Sprite old = background.sprite;
            if (old != null && sprite.bounds.size.y > 0f)
            {
                float keepHeight = old.bounds.size.y / sprite.bounds.size.y;
                baseScale = new Vector3(baseScale.x * keepHeight, baseScale.y * keepHeight, baseScale.z);
            }

            background.sprite = sprite;

            if (mainCamera != null)
                FitToCamera();
        }

        background.color = tint;
    }

    public IEnumerator FadeTo(Sprite sprite, Color targetTint, float duration)
    {
        float half = Mathf.Max(duration * 0.5f, 0.0001f);
        Color from = tint;

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            SetColor(Color.Lerp(from, Color.black, t / half));
            yield return null;
        }

        ApplyLook(sprite, Color.black);

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            SetColor(Color.Lerp(Color.black, targetTint, t / half));
            yield return null;
        }

        ApplyLook(null, targetTint);
    }

    private void SetColor(Color color)
    {
        if (background != null) background.color = color;
    }

    public static float GetCoverScale(float backgroundWidth, float viewWidth)
    {
        return Mathf.Max(1f, viewWidth / backgroundWidth);
    }

    public static float WrapOffset(float offset, float tileWidth)
    {
        if (tileWidth <= 0f)
            return 0f;

        float half = tileWidth * 0.5f;
        return Mathf.Repeat(offset + half, tileWidth) - half;
    }

    private float TileWidth => background.sprite != null
        ? background.sprite.bounds.size.x * Mathf.Abs(background.transform.localScale.x)
        : 0f;

    private void FitToCamera()
    {
        fittedAspect = mainCamera.aspect;
        fittedSize = mainCamera.orthographicSize;
        float viewWidth = mainCamera.orthographicSize * 2f * mainCamera.aspect;

        background.transform.localScale = baseScale;

        Sprite sprite = background.sprite;
        if (sprite != null)
        {
            background.drawMode = SpriteDrawMode.Tiled;
            background.tileMode = SpriteTileMode.Continuous;
            background.size = new Vector2(sprite.bounds.size.x * TileCount, sprite.bounds.size.y);

            float tileHeight = sprite.bounds.size.y * Mathf.Abs(baseScale.y);
            float scale = Mathf.Max(GetCoverScale(TileWidth, viewWidth), GetCoverScale(tileHeight, mainCamera.orthographicSize * 2f));
            background.transform.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
        }

        offset = WrapOffset(offset, TileWidth);
        ApplyOffset();
    }

    public void Scroll(float distance)
    {
        if (background == null || mainCamera == null)
            return;

        offset = WrapOffset(offset + distance, TileWidth);
        ApplyOffset();
    }

    private void ApplyOffset()
    {
        Vector3 position = background.transform.position;
        position.x = mainCamera.transform.position.x + offset;
        position.y = mainCamera.transform.position.y + offsetY;
        background.transform.position = position;
    }

    private void Update()
    {
        if (background == null || mainCamera == null)
            return;

        if (!Mathf.Approximately(mainCamera.aspect, fittedAspect) ||
            !Mathf.Approximately(mainCamera.orthographicSize, fittedSize))
        {
            FitToCamera();
        }

        Scroll(moveSpeed * Time.deltaTime);
    }
}
