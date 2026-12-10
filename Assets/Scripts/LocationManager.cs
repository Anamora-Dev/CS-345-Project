
using System;
using System.Collections.Generic;
using UnityEngine;

public class LocationManager : MonoBehaviour
{
    public static LocationManager Instance { get; private set; }

    [Header("All Locations (in database order)")]
    public LocationData[] locations;

    public LocationData Current { get; private set; }

    public event Action<LocationData> OnLocationChanged;
    public event Action OnLocationsChanged;

    private HashSet<LocationData> unlockedLocations = new();

    public IReadOnlyCollection<LocationData> UnlockedLocations =>
        unlockedLocations;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Starting location.
        if (locations != null && locations.Length > 0 && locations[0] != null)
        {
            UnlockLocation(locations[0]);
            Current = locations[0];
        }
        else
        {
            Debug.LogError("LocationManager needs at least one starting location.", this);
        }
    }

    void Start()
    {
        // Apply any milestones that should already be unlocked.
        if (RecipeBook.Instance != null)
            RecipeBook.Instance.SyncProgression();

        if (Current != null)
            OnLocationChanged?.Invoke(Current);
    }

    public bool IsUnlocked(LocationData location)
    {
        return location != null && unlockedLocations.Contains(location);
    }

    public void UnlockLocation(LocationData location)
    {
        if (location == null)
            return;

        if (!unlockedLocations.Add(location))
            return;

        Debug.Log("Unlocked location: " + location.displayName);
        OnLocationsChanged?.Invoke();
    }

    public bool SetLocation(LocationData location)
    {
        if (GameManager.Instance == null || !GameManager.Instance.CanShop)
        {
            Debug.Log("You can only change locations between days!");
            return false;
        }

        if (location == null || !IsUnlocked(location))
            return false;

        if (location == Current)
            return true;

        Current = location;

        OnLocationChanged?.Invoke(location);
        OnLocationsChanged?.Invoke();

        Debug.Log("Switched to location: " + location.displayName);

        return true;
    }

    public bool SetLocationForDeveloperShortcut(LocationData location)
    {
        if (location == null)
        {
            Debug.LogError("Developer shortcut cannot select a missing location.", this);
            return false;
        }

        UnlockLocation(location);
        if (location == Current)
            return true;

        Current = location;
        OnLocationChanged?.Invoke(location);
        OnLocationsChanged?.Invoke();
        Debug.Log("Switched to location: " + location.displayName);
        return true;
    }
}
