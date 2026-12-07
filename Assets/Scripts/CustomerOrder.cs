using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CustomerOrder
{
    public int ticketNumber;
    public string customerName = "Customer";
    public List<MenuEntry> items = new();
    public bool[] itemCompleted;
    public bool isExpired;

    public float TotalExpectedTime
    {
        get
        {
            if (items == null || items.Count == 0) return 0f;
            float sum = 0f;
            foreach (var entry in items)
                if (entry != null) sum += Mathf.Max(0f, entry.expectedPrepTime);
            return sum;
        }
    }

    public void EnsureStateArrays()
    {
        int count = items != null ? items.Count : 0;
        if (itemCompleted == null || itemCompleted.Length != count)
            itemCompleted = new bool[count];
    }

    /// Marks the first unfinished item built by this recipe as done.
    /// Returns its index, or -1 if nothing on the order matches.
    /// Call this from TicketView.TryMarkItemComplete, then strike through that line.
    public int CompleteFirstMatching(Recipe deliveredRecipe)
    {
        if (deliveredRecipe == null || items == null) return -1;
        EnsureStateArrays();

        for (int i = 0; i < items.Count; i++)
        {
            if (itemCompleted[i] || items[i] == null) continue;
            if (items[i].recipe != deliveredRecipe) continue;

            itemCompleted[i] = true;
            return i;
        }
        return -1;
    }
}
