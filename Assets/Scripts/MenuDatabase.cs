using System;
using System.Collections.Generic;
using UnityEngine;

/// Design-time menu data. Nothing here changes while the game runs;
/// what's currently unlocked lives on RecipeBook.
[CreateAssetMenu(menuName = "Food/Menu Database")]
public class MenuDatabase : ScriptableObject
{
    [Serializable]
    public struct EntryWeight
    {
        public MenuEntry entry;
        [Min(0.01f)] public float weight;
    }

    [Serializable]
    public class LocationProfile
    {
        public string locationName = "Location 1";
        [Tooltip("Items not listed here get weight 1.")]
        public List<EntryWeight> weights = new();

        public float GetWeight(MenuEntry entry)
        {
            if (entry == null || weights == null) return 1f;
            foreach (var w in weights)
                if (w.entry == entry)
                    return Mathf.Max(0.01f, w.weight);
            return 1f;
        }
    }

    [Header("Menu")]
    [Tooltip("Every menu item in the game, in the order the Recipes app lists them.")]
    public List<MenuEntry> allEntries = new();

    [Tooltip("Items unlocked when a new game starts.")]
    public List<MenuEntry> startUnlocked = new();

    [Header("Locations")]
    public List<LocationProfile> locations = new();

    public float GetWeight(MenuEntry entry, int locationIndex)
    {
        bool valid = locations != null && locationIndex >= 0 && locationIndex < locations.Count;
        return valid ? locations[locationIndex].GetWeight(entry) : 1f;
    }
}
