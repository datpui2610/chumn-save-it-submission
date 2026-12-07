using UnityEngine;

public class ShopManager : MonoBehaviour
{
    [Header("Shop UI")]
    public GameObject shopPanel;

    private bool isShopOpen = false;

    public bool IsShopOpen => isShopOpen;

    private void Start()
    {
        if (shopPanel != null && !isShopOpen)
        {
            shopPanel.SetActive(false);
        }
    }

    public void OpenShop()
    {
        if (shopPanel == null)
        {
            Debug.LogError(
                "❌ ShopManager chưa được gán ShopPanel!"
            );

            return;
        }

        isShopOpen = true;

        UiPanelTransition.Show(shopPanel);

        Time.timeScale = 0f;
    }

    public void CloseShop()
    {
        if (shopPanel == null)
        {
            Debug.LogError(
                "❌ ShopManager chưa được gán ShopPanel!"
            );

            return;
        }

        isShopOpen = false;

        UiPanelTransition.Hide(shopPanel);

        Time.timeScale = 1f;
    }

    public void ContinueGame()
    {
        CloseShop();
    }
}
