
using TMPro;
using UnityEngine;

public class WebstaurantApp : MonoBehaviour
{
    [SerializeField] TMP_Text balanceText;
    [SerializeField] WebstaurantItemButton[] itemButtons;

    void OnEnable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnStockChanged += OnStockChanged;

        if (GameManager.Instance != null)
            GameManager.Instance.OnCoinsChanged += Refresh;

        Refresh();
    }

    void OnDisable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnStockChanged -= OnStockChanged;

        if (GameManager.Instance != null)
            GameManager.Instance.OnCoinsChanged -= Refresh;
    }

    void OnStockChanged(InventoryItem item, int amount)
    {
        Refresh();
    }

    public void Refresh()
    {
        if (GameManager.Instance == null)
            return;

        if (balanceText != null)
            balanceText.text = "Balance: $" + GameManager.Instance.Coins;

        bool canShop = GameManager.Instance.CanShop;

        foreach (WebstaurantItemButton item in itemButtons)
        {
            if (item != null)
                item.Refresh(canShop);
        }
    }
}
