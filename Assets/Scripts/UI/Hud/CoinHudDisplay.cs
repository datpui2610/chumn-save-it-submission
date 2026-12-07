using System.Globalization;
using TMPro;
using UnityEngine;

public class CoinHudDisplay : MonoBehaviour
{
    private const float BumpDuration = 0.15f;
    private const float BumpPeak = 0.15f;

    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform bumpTarget;
    [SerializeField] private RectTransform coinIcon;

    private int pending;
    private int lastShown = -1;
    private int lastTarget = -1;
    private float bumpStart = -10f;

    public static CoinHudDisplay Active { get; private set; }

    public RectTransform CoinIcon => coinIcon;

    public static string FormatCoins(int coins)
    {
        return coins.ToString("N0", CultureInfo.InvariantCulture);
    }

    public static int GetDisplayedCoins(int realCoins, int pendingCoins)
    {
        return Mathf.Clamp(realCoins - pendingCoins, 0, realCoins);
    }

    public const float RollTime = 0.6f;
    private const int CountByOneLimit = 30;
    private const float RollEase = 0.06f;

    public static int RollToward(int current, int target, float deltaTime)
    {
        if (target <= current)
            return target;

        if (deltaTime <= 0f)
            return current;

        int gap = target - current;
        int step = gap <= CountByOneLimit ? 1 : Mathf.Max(1, Mathf.CeilToInt(gap * deltaTime / RollEase));
        return Mathf.Min(target, current + step);
    }

    public static float GetBumpScale(float elapsed)
    {
        if (elapsed < 0f || elapsed > BumpDuration)
            return 1f;

        return 1f + BumpPeak * Mathf.Sin(Mathf.PI * elapsed / BumpDuration);
    }

    public void AddPending(int amount)
    {
        pending += Mathf.Max(0, amount);
    }

    public void Land(int amount)
    {
        pending = Mathf.Max(0, pending - Mathf.Max(0, amount));
    }

    private void OnEnable()
    {
        Active = this;
    }

    private void OnDisable()
    {
        if (Active == this)
            Active = null;

        pending = 0;
    }

    private void Update()
    {
        if (CoinManager.Instance == null || label == null)
            return;

        int target = GetDisplayedCoins(CoinManager.Instance.CurrentCoins, pending);

        if (lastTarget >= 0 && target > lastTarget)
            bumpStart = Time.unscaledTime;
        lastTarget = target;

        int shown = lastShown < 0 ? target : RollToward(lastShown, target, Time.unscaledDeltaTime);
        if (shown != lastShown)
        {
            lastShown = shown;
            label.text = FormatCoins(shown);
        }

        if (bumpTarget != null)
        {
            float scale = GetBumpScale(Time.unscaledTime - bumpStart);
            bumpTarget.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
