
using System;
using System.Collections.Generic;
using UnityEngine;

/// Design-time menu data.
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

    [Serializable]
    public class ProgressionMilestone
    {
        [Min(1)] public int unlockDay;
        public LocationData location;
        public List<MenuEntry> recipes = new();
    }

    [Header("Menu")]
    public List<MenuEntry> allEntries = new();
    public List<MenuEntry> startUnlocked = new();

    [Header("Locations")]
    public List<LocationProfile> locations = new();

    [Header("Progression")]
    public List<ProgressionMilestone> milestones = new();

    public float GetWeight(MenuEntry entry, int locationIndex)
    {
        bool valid = locations != null &&
                     locationIndex >= 0 &&
                     locationIndex < locations.Count;

        return valid ? locations[locationIndex].GetWeight(entry) : 1f;
    }
}
