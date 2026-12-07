using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReviveUI : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Button adButton;
    [SerializeField] private TMP_Text adLabel;
    [SerializeField] private Button starButton;
    [SerializeField] private TMP_Text starLabel;

    private float adRemaining = -1f;

    public bool IsWatchingAd => adRemaining >= 0f;

    public static string FormatAdWait(float remaining)
    {
        return Loc.Format("revive.ad_wait", Mathf.Max(1, Mathf.CeilToInt(remaining)));
    }

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
    }

    private void OnEnable()
    {
        adRemaining = -1f;
        Refresh();
    }

    public void WatchAd()
    {
        if (gameManager == null || !gameManager.CanReviveWithAd || IsWatchingAd)
            return;

        adRemaining = ReviveRules.AdSeconds;
        Refresh();
    }

    public void ReviveWithStar()
    {
        if (gameManager == null || IsWatchingAd)
            return;

        gameManager.ReviveWithStar();
    }

    private void Update()
    {
        if (IsWatchingAd)
        {
            adRemaining -= Time.unscaledDeltaTime;
            if (adRemaining <= 0f)
            {
                adRemaining = -1f;
                gameManager.ReviveAfterAd();
                return;
            }
        }

        Refresh();
    }

    private void Refresh()
    {
        if (gameManager == null)
            return;

        if (adButton != null)
            adButton.interactable = !IsWatchingAd && gameManager.CanReviveWithAd;
        if (adLabel != null)
            adLabel.text = IsWatchingAd
                ? FormatAdWait(adRemaining)
                : Loc.Get(ReviveRules.CanReviveWithAd(gameManager.AdRevivesUsed) ? "revive.ad" : "revive.ad_used");

        if (starButton != null)
            starButton.interactable = !IsWatchingAd && gameManager.CanReviveWithStar;
        if (starLabel != null)
            starLabel.text = GetStarLabel(gameManager.StarRevivesUsed, StarWallet.Balance);
    }

    public static string GetStarLabel(int starRevivesUsed, int balance)
    {
        if (starRevivesUsed >= ReviveRules.MaxStarRevives)
            return Loc.Get("revive.star_used");

        int missing = ReviveRules.GetMissingStars(starRevivesUsed, balance);
        return missing > 0
            ? Loc.Format("revive.star_short", missing)
            : Loc.Format("revive.star", ReviveRules.GetStarCost(starRevivesUsed));
    }
}
