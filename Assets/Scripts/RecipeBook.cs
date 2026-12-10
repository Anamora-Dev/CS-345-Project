using System;
using System.Collections.Generic;
using UnityEngine;

/// Runtime menu state: which items are unlocked this playthrough, and picking
/// what a customer orders. Reads its data from a MenuDatabase asset and never
/// writes back to it, so unlocking in Play mode doesn't change the asset.
public class RecipeBook : MonoBehaviour
{
    public static RecipeBook Instance { get; private set; }

    [SerializeField] MenuDatabase database;

    readonly HashSet<MenuEntry> unlocked = new();

    /// Fired when something gets unlocked (Recipes app listens to refresh greyed-out items).
    public event Action OnChanged;

    public MenuDatabase Database => database;

    /// Every menu item, in display order (locked ones included).
    public IReadOnlyList<MenuEntry> All =>
        database != null ? database.allEntries : (IReadOnlyList<MenuEntry>)Array.Empty<MenuEntry>();

    public int UnlockedCount => unlocked.Count;

    void Start()
    {
        if (GameManager.Instance != null)
            UnlockMilestonesForDay(GameManager.Instance.CurrentDay);
    }
    
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Keep unlocks when switching between the van, kitchen and end-of-day scenes.
        // (RecipeBook must be on a root object, not a child, for this to work.)
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
        else
            Debug.LogWarning("RecipeBook should be on a root GameObject so it survives scene changes.", this);

        if (database == null)
        {
            Debug.LogError("RecipeBook needs a MenuDatabase assigned.", this);
            return;
        }

        foreach (var e in database.startUnlocked)
            if (e != null) unlocked.Add(e);
    }

    public bool IsUnlocked(MenuEntry entry) => entry != null && unlocked.Contains(entry);

    public void Unlock(MenuEntry entry)
    {
        if (entry != null && unlocked.Add(entry)) OnChanged?.Invoke();
    }

    /// Picks a random unlocked item, weighted by the location's profile.
    public MenuEntry PickWeighted(int locationIndex)
    {
        if (database == null) return null;

        float total = 0f;
        foreach (var e in database.allEntries)
            if (IsUnlocked(e)) total += database.GetWeight(e, locationIndex);

        if (total <= 0f) return null;

        float roll = UnityEngine.Random.Range(0f, total);
        MenuEntry last = null;
        foreach (var e in database.allEntries)
        {
            if (!IsUnlocked(e)) continue;
            last = e;
            roll -= database.GetWeight(e, locationIndex);
            if (roll <= 0f) return e;
        }
        return last;
    }


    public void UnlockMilestonesForDay(int day)
    {
        if (database == null || database.milestones == null)
            return;

        foreach (var milestone in database.milestones)
        {
            if (milestone == null || milestone.unlockDay > day)
                continue;
            
            if (LocationManager.Instance != null)
                LocationManager.Instance.UnlockLocation(milestone.location);

            foreach (MenuEntry entry in milestone.recipes)
            {
                Unlock(entry);
            }

            Debug.Log("Unlocked new recipes for Day " + day);
        }
    }

    public bool IsIngredientUnlocked(IngredientData ingredient)
    {
        if (ingredient == null)
            return false;

        foreach (MenuEntry entry in unlocked)
        {
            if (entry == null)
                continue;

            // Check ingredients explicitly added to the menu entry.
            if (entry.additionalIngredients != null)
            {
                foreach (IngredientData extra in entry.additionalIngredients)
                {
                    if (extra == ingredient)
                        return true;
                }
            }

            // Check ingredients used directly in the recipe.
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
