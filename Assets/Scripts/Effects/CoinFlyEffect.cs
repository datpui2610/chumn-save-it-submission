using UnityEngine;
using UnityEngine.UI;

public class CoinFlyEffect : MonoBehaviour
{
    public const float FlightDuration = 0.6f;
    public const float Stagger = 0.05f;
    public const float ArcHeight = 150f;
    public const int MaxActiveCoins = 20;

    private const float CoinSize = 40f;

    private static int activeCoins;

    private CoinHudDisplay display;
    private RectTransform rect;
    private Vector2 from;
    private Vector2 to;
    private float delay;
    private float elapsed;
    private int value;
    private bool landed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        activeCoins = 0;
    }

    public static int GetCoinCount(int amount)
    {
        if (amount <= 0)
            return 0;

        return amount < 10 ? 1 : amount < 20 ? 2 : 3;
    }

    public static int[] SplitAmount(int amount, int count)
    {
        var parts = new int[count];
        for (int i = 0; i < count; i++)
            parts[i] = amount / count + (i < amount % count ? 1 : 0);

        return parts;
    }

    public static Vector2 GetFlightPosition(Vector2 from, Vector2 to, float t)
    {
        t = Mathf.Clamp01(t);
        Vector2 control = (from + to) * 0.5f + new Vector2(0f, ArcHeight);
        float u = 1f - t;
        return u * u * from + 2f * u * t * control + t * t * to;
    }

    public static void Spawn(Vector3 worldPosition, int amount)
    {
        CoinHudDisplay target = CoinHudDisplay.Active;
        int count = GetCoinCount(amount);

        if (target == null || target.CoinIcon == null || count == 0 || activeCoins + count > MaxActiveCoins)
            return;

        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera camera = Camera.main;
        if (canvas == null || camera == null)
            return;

        RectTransform canvasRect = (RectTransform)canvas.transform;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, camera.WorldToScreenPoint(worldPosition), uiCamera, out Vector2 start);
        Vector2 end = canvasRect.InverseTransformPoint(target.CoinIcon.position);

        Image icon = target.CoinIcon.GetComponent<Image>();
        Sprite sprite = icon != null ? icon.sprite : null;

        Transform shop = canvasRect.Find("ShopPanel");
        int siblingIndex = shop != null ? shop.GetSiblingIndex() : canvasRect.childCount;

        target.AddPending(amount);
        int[] parts = SplitAmount(amount, count);

        for (int i = 0; i < parts.Length; i++)
            Create(canvasRect, siblingIndex, sprite, start, end, i * Stagger, parts[i], target);
    }

    private static void Create(RectTransform canvas, int siblingIndex, Sprite sprite, Vector2 from, Vector2 to,
        float delay, int value, CoinHudDisplay display)
    {
        GameObject go = new GameObject("CoinFly", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        go.transform.SetSiblingIndex(Mathf.Min(siblingIndex, canvas.childCount - 1));

        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        CoinFlyEffect coin = go.AddComponent<CoinFlyEffect>();
        coin.rect = (RectTransform)go.transform;
        coin.rect.sizeDelta = new Vector2(CoinSize, CoinSize);
        coin.rect.localPosition = from;
        coin.from = from;
        coin.to = to;
        coin.delay = delay;
        coin.value = value;
        coin.display = display;

        activeCoins++;
    }

    private void Update()
    {
        if (delay > 0f)
        {
            delay -= Time.unscaledDeltaTime;
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        float t = elapsed / FlightDuration;
        rect.localPosition = GetFlightPosition(from, to, t);

        if (t >= 1f)
            Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (!landed)
        {
            landed = true;

            if (display != null)
                display.Land(value);
        }

        activeCoins = Mathf.Max(0, activeCoins - 1);
    }
}
