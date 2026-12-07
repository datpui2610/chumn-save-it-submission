using UnityEngine;

public class ShieldSkill : ActiveSkill
{
    private const float GridPadding = 4f;
    private const int DomeSortingOrder = 9;
    private const float PopDuration = 0.3f;
    private const float FadeDuration = 0.3f;

    private static readonly Color DomeColor = new Color(0.6f, 0.95f, 1f, 0.85f);
    private static readonly Color BlockFlashColor = new Color(0.75f, 0.95f, 1f, 0.9f);

    [SerializeField] private SpriteRenderer planeRenderer;
    [SerializeField] private AudioClip activateSFX;
    [SerializeField] private float shellThickness = 1.2f;

    private ShieldShape shape;
    private Sprite shapeSource;
    private Sprite shellSprite;
    private float shellSpriteThickness;
    private SpriteRenderer dome;
    private float activeTimer;
    private float activeElapsed;
    private float fadeTimer;
    private float glow;

    protected override ShopItemId ItemId => ShopItemId.Shield;

    public override bool IsActive => activeTimer > 0f;

    public static float GetDuration(int level)
    {
        return 2f + level;
    }

    public static float GetCooldown(int level)
    {
        return 29f - 4f * level;
    }

    public static bool CanActivate(int level, bool isActive, float cooldownRemaining, float timeScale)
    {
        return level >= 1 && !isActive && cooldownRemaining <= 0f && timeScale != 0f;
    }

    public static float GetMeteorRadius(MeteorHealth meteor)
    {
        Collider2D collider = meteor != null ? meteor.GetComponentInChildren<Collider2D>() : null;
        if (collider == null)
            return 0f;

        Vector3 extents = collider.bounds.extents;
        return Mathf.Max(extents.x, extents.y);
    }

    public bool Contains(Vector2 worldPoint, float extraRadius)
    {
        if (!EnsureShape())
            return false;

        Vector2 local = planeRenderer.transform.InverseTransformPoint(worldPoint);
        float worldPerLocal = WorldPerLocal();

        return ShieldShape.IsInsideShell(shape.DistanceToHull(local), shellThickness / worldPerLocal, extraRadius / worldPerLocal);
    }

    private void Start()
    {
        EnsureShape();
    }

    private void OnDestroy()
    {
        ReleaseShellSprite();

        if (dome != null)
        {
            Destroy(dome.gameObject);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            TryActivate();
        }

        float dt = Time.deltaTime;

        if (IsActive)
        {
            activeElapsed += dt;
            activeTimer -= dt;
            BlockMeteors();

            if (activeTimer <= 0f && cooldownRemaining <= 0f)
            {
                Deactivate();
            }
        }
        else if (cooldownRemaining > 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
        }

        UpdateDome(dt);
    }

    public bool TryActivate()
    {
        if (!CanActivate(Level, IsActive, cooldownRemaining, Time.timeScale))
            return false;

        if (!EnsureShape())
            return false;

        activeTimer = GetDuration(Level);
        activeElapsed = 0f;
        fadeTimer = 0f;
        glow = 0f;

        EnsureDome();

        if (activateSFX != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(activateSFX);
        }

        return true;
    }

    public void Break()
    {
        if (IsActive)
        {
            Deactivate();
            glow = 0.8f;
        }
    }

    private void Deactivate()
    {
        activeTimer = 0f;
        cooldownTotal = GetCooldown(Level);
        cooldownRemaining = cooldownTotal;
        fadeTimer = FadeDuration;
    }

    private void BlockMeteors()
    {
        if (!EnsureShape())
            return;

        foreach (MeteorHealth meteor in FindObjectsByType<MeteorHealth>())
        {
            if (meteor == null || !Contains(meteor.transform.position, GetMeteorRadius(meteor)))
                continue;

            if (meteor.IsBoss)
            {
                Break();
                return;
            }

            Vector3 position = meteor.transform.position;
            meteor.BlockedByShield();

            glow = 0.5f;
            FlashEffect.Spawn(position, BlockFlashColor, 3f, 0.2f);
        }
    }

    private bool EnsureShape()
    {
        if (planeRenderer == null || planeRenderer.sprite == null)
            return false;

        if (shape == null || shapeSource != planeRenderer.sprite)
        {
            float planeScale = Mathf.Max(0.0001f, Mathf.Abs(planeRenderer.transform.lossyScale.x));
            shape = ShieldShape.FromSprite(planeRenderer.sprite, PixelWorld.CellSize / planeScale, GridPadding);
            shapeSource = planeRenderer.sprite;
            ReleaseShellSprite();
        }

        return true;
    }

    private float WorldPerLocal()
    {
        Vector3 scale = planeRenderer.transform.lossyScale;
        return Mathf.Max(0.0001f, (Mathf.Abs(scale.x) + Mathf.Abs(scale.y)) * 0.5f);
    }

    private void EnsureDome()
    {
        if (dome != null || planeRenderer == null)
            return;

        GameObject go = new GameObject("ShieldDome");
        go.transform.SetParent(planeRenderer.transform, false);

        dome = go.AddComponent<SpriteRenderer>();
        dome.sortingLayerID = planeRenderer.sortingLayerID;
        dome.sortingOrder = DomeSortingOrder;
        dome.color = DomeColor;
    }

    private void ReleaseShellSprite()
    {
        if (shellSprite == null)
            return;

        if (dome != null && dome.sprite == shellSprite)
        {
            dome.sprite = null;
        }

        Destroy(shellSprite.texture);
        Destroy(shellSprite);
        shellSprite = null;
    }

    private void UpdateDome(float dt)
    {
        if (dome == null)
            return;

        bool visible = IsActive || fadeTimer > 0f;

        if (dome.gameObject.activeSelf != visible)
        {
            dome.gameObject.SetActive(visible);
        }

        if (!visible || !EnsureShape())
            return;

        if (shellSprite == null || !Mathf.Approximately(shellSpriteThickness, shellThickness))
        {
            ReleaseShellSprite();
            shellSprite = shape.CreateShellSprite(shellThickness / WorldPerLocal());
            shellSpriteThickness = shellThickness;
            dome.sprite = shellSprite;
        }

        float pop = IsActive ? EaseOut(Mathf.Clamp01(activeElapsed / PopDuration)) : 1f;

        float alpha = IsActive
            ? pop * (DomeColor.a + Mathf.Sin(activeElapsed * 6f) * 0.1f) + glow
            : DomeColor.a * (fadeTimer / FadeDuration);

        Color c = DomeColor;
        c.a = Mathf.Clamp01(alpha);
        dome.color = c;

        glow = Mathf.Max(0f, glow - dt * 3f);

        if (!IsActive)
        {
            fadeTimer = Mathf.Max(0f, fadeTimer - dt);
        }
    }

    private static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
}
