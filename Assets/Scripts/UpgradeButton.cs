using UnityEngine;
using UnityEngine.UI;

public class UpgradeButton : MonoBehaviour
{
    public static int potLevel = 0;
    public static int panLevel = 0;
    public static int cuttingBoardLevel = 0;
    public static int coffeeMachineLevel = 0;
    public static int ovenLevel = 0;

    public string appliance;
    public Image[] indicators;
    public int level = 0;
    public int price = 50;

    public void BuyUpgrade()
    {
        Debug.Log("buy upgrade");
        if (level >= indicators.Length)
            return;

        if (!GameManager.Instance.TrySpendCoins(price))
            return;

        indicators[level].color = Color.green;
        level++;

        switch (appliance)
        {
            case "Pot":
                potLevel = level;
                break;
            case "Pan":
                panLevel = level;
                break;
            case "CuttingBoard":
                cuttingBoardLevel = level;
                break;
            case "CoffeeMachine":
                coffeeMachineLevel = level;
                break;
            case "Oven":
                ovenLevel = level;
                break;
        }        
    }
}