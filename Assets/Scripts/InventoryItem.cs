using UnityEngine;

[CreateAssetMenu(menuName = "FoodTruck/Inventory Item")]
public class InventoryItem : ScriptableObject
{
    public IngredientData ingredient;

    [Header("Purchase")]
    public int price = 5;
    public int packageQuantity = 10;

    [Header("Starting Inventory")]
    public int startingStock = 10;
}