
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WebstaurantItemButton : MonoBehaviour
{
    [Header("Item")]
    [SerializeField] InventoryItem item;

    [Header("UI")]
    [SerializeField] Image icon;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text stockText;
    [SerializeField] TMP_Text priceText;
    [SerializeField] Button buyButton;

    WebstaurantApp app;

    void Awake()
    {
        app = GetComponentInParent<WebstaurantApp>();
        buyButton.onClick.AddListener(Buy);
    }

    public void Refresh(bool canShop)
    {
        if (item == null || InventoryManager.Instance == null)
            return;

        int stock = InventoryManager.Instance.GetStock(item);

        if (icon != null && item.ingredient != null)
            icon.sprite = item.ingredient.dragSprite;

        if (nameText != null)
            nameText.text = item.ingredient != null
                ? item.ingredient.name : item.name;

        if (stockText != null)
            stockText.text = "In Stock: " + stock;

        if (priceText != null)
            priceText.text = "$" + item.price +
                " / Pack of " + item.packageQuantity;

        // Grey out items when the player has none.
        Color itemColor = stock <= 0 ? Color.gray : Color.white;

        if (icon != null)
            icon.color = itemColor;

        if (nameText != null)
            nameText.color = itemColor;

        if (stockText != null)
            stockText.color = itemColor;

        if (priceText != null)
            priceText.color = itemColor;

        // Zero stock does NOT prevent purchasing a new pack.
        buyButton.interactable =
            canShop &&
            GameManager.Instance.Coins >= item.price;
    }

    void Buy()
    {
        if (InventoryManager.Instance == null)
            return;

        if (InventoryManager.Instance.TryPurchase(item))
        {
            app.Refresh();
            Debug.Log("Purchased " + item.name);
        }
    }
}
