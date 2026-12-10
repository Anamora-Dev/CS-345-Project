
using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    private Dictionary<InventoryItem, int> stock = new();

    public event Action<InventoryItem, int> OnStockChanged;

    [SerializeField] InventoryItem[] inventoryItems;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        foreach (InventoryItem item in inventoryItems)
        {
            if (item != null && !stock.ContainsKey(item))
                stock.Add(item, Mathf.Max(0, item.startingStock));
        }
    }

    public int GetStock(InventoryItem item)
    {
        if (item == null || !stock.ContainsKey(item))
            return 0;

        return stock[item];
    }

    public bool TryConsume(InventoryItem item)
    {
        if (item == null)
            return true;

        int amount = GetStock(item);

        if (amount <= 0)
            return false;

        stock[item]--;
        OnStockChanged?.Invoke(item, stock[item]);

        return true;
    }

    public void AddStock(InventoryItem item, int amount)
    {
        if (item == null || amount <= 0)
            return;

        if (!stock.ContainsKey(item))
            stock.Add(item, 0);

        stock[item] += amount;
        OnStockChanged?.Invoke(item, stock[item]);
    }

    public bool TryPurchase(InventoryItem item)
    {
        if (item == null || GameManager.Instance == null)
            return false;

        if (!GameManager.Instance.CanShop)
        {
            Debug.Log("You can only shop between days!");
            return false;
        }

        if (item.packageQuantity <= 0 || item.price < 0)
            return false;

        if (!GameManager.Instance.TrySpendCoins(item.price))
            return false;

        AddStock(item, item.packageQuantity);
        return true;
    }
}
