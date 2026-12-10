using UnityEngine;
using TMPro;

public class RestockButton : MonoBehaviour
{
    public TMP_Text stockText;
    public int stock = 5;
    public int price = 10;
    public int quantity = 5;

    public void BuyStock()
    {
        Debug.Log("buy stock");
        if (!GameManager.Instance.TrySpendCoins(price))
            return;

        stock += quantity;
        stockText.text = "Stock: " + stock.ToString();
    }
}