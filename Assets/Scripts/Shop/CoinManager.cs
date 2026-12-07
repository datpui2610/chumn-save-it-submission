using UnityEngine;
using TMPro;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance;

    [Header("Coin")]
    [SerializeField] private int currentCoins = 0;

    [Header("Gameplay Coin UI")]
    [SerializeField] private TMP_Text gameplayCoinText;

    [Header("Shop Coin UI")]
    [SerializeField] private TMP_Text shopCoinText;

    public int CurrentCoins => currentCoins;

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        UpdateCoinUI();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        currentCoins += amount;

        UpdateCoinUI();
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0)
            return false;

        if (currentCoins < amount)
        {
            return false;
        }

        currentCoins -= amount;

        UpdateCoinUI();

        return true;
    }

    public bool HasEnoughCoins(int amount)
    {
        return currentCoins >= amount;
    }

    public void SetCoins(int amount)
    {
        currentCoins =
            Mathf.Max(
                amount,
                0
            );

        UpdateCoinUI();
    }

    private void UpdateCoinUI()
    {
        string coinDisplay =
            CoinHudDisplay.FormatCoins(
                currentCoins
            );

        if (gameplayCoinText != null)
        {
            gameplayCoinText.text =
                coinDisplay;
        }

        if (shopCoinText != null)
        {
            shopCoinText.text =
                coinDisplay;
        }
    }
}
