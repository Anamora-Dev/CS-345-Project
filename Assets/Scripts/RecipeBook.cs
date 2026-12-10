
using System;
using System.Collections.Generic;
using UnityEngine;

/// Runtime menu state: which items are unlocked this playthrough.
public class RecipeBook : MonoBehaviour
{
    public static RecipeBook Instance { get; private set; }

    [SerializeField] MenuDatabase database;

    readonly HashSet<MenuEntry> unlocked = new();

    public event Action OnChanged;

    public MenuDatabase Database => database;

    public IReadOnlyList<MenuEntry> All =>
        database != null
            ? database.allEntries
            : (IReadOnlyList<MenuEntry>)Array.Empty<MenuEntry>();

    public int UnlockedCount => unlocked.Count;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
        else
            Debug.LogWarning("RecipeBook should be on a root GameObject.", this);

        if (database == null)
        {
            Debug.LogError("RecipeBook needs a MenuDatabase assigned.", this);
            return;
        }

        foreach (var entry in database.startUnlocked)
        {
            if (entry != null)
                unlocked.Add(entry);
        }
    }

    void Start()
    {
        SyncProgression();
    }

    public void SyncProgression()
    {
        int day = GameManager.Instance != null
            ? GameManager.Instance.CurrentDay
            : 1;

        UnlockMilestonesForDay(day);
    }

    public bool IsUnlocked(MenuEntry entry)
    {
        return entry != null && unlocked.Contains(entry);
    }

    public void Unlock(MenuEntry entry)
    {
        if (entry != null && unlocked.Add(entry))
            OnChanged?.Invoke();
    }

    public void UnlockMilestonesForDay(int day)
    {
        Debug.Log("Checking milestones for Day " + day);
        if (database == null || database.milestones == null)
            return;
        

        foreach (var milestone in database.milestones)
        {
            if (milestone == null || milestone.unlockDay > day)
                continue;

            bool unlockedSomething = false;

            // Unlock the location associated with this milestone.
            if (milestone.location != null)
            {
                if (LocationManager.Instance != null)
                {
                    LocationManager.Instance.UnlockLocation(milestone.location);
                }
                else
                {
                    Debug.LogWarning(
                        "LocationManager is missing. Location will be unlocked when it initializes.",
                        this
                    );
                }
            }

            // Unlock all recipes associated with this milestone.
            if (milestone.recipes != null)
            {
                foreach (MenuEntry entry in milestone.recipes)
                {
                    if (entry != null && unlocked.Add(entry))
                        unlockedSomething = true;
                }
            }

            if (unlockedSomething)
            {
                Debug.Log("New recipes unlocked for Day " + day);
                OnChanged?.Invoke();
            }
        }
    }

    /// Picks a random unlocked item, weighted by location.
    public MenuEntry PickWeighted(int locationIndex)
    {
        if (database == null)
            return null;

        float total = 0f;

        foreach (var entry in database.allEntries)
        {
            if (IsUnlocked(entry))
                total += database.GetWeight(entry, locationIndex);
        }

        if (total <= 0f)
            return null;

        float roll = UnityEngine.Random.Range(0f, total);
        MenuEntry last = null;

        foreach (var entry in database.allEntries)
        {
            if (!IsUnlocked(entry))
                continue;

            last = entry;
            roll -= database.GetWeight(entry, locationIndex);

            if (roll <= 0f)
                return entry;
        }

        return last;
    }

    public bool IsIngredientUnlocked(IngredientData ingredient)
    {
        if (ingredient == null)
            return false;

        foreach (MenuEntry entry in unlocked)
        {
            if (entry == null)
                continue;

            if (entry.additionalIngredients != null)
            {
                foreach (IngredientData extra in entry.additionalIngredients)
                {
                    if (extra == ingredient)
                        return true;
                }
            }

            if (entry.recipe == null || entry.recipe.steps == null)
                continue;

            foreach (Recipe.Step step in entry.recipe.steps)
            {
                if (step.ingredient == ingredient)
                    return true;
            }
        }

        return false;
    }
}
