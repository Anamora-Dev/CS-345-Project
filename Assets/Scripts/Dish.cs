using UnityEngine;
using UnityEngine.Serialization;

public abstract class Dish : MonoBehaviour, IDropTarget
{
    [Header("Renderers")]
    [FormerlySerializedAs("plateRenderer")]
    [FormerlySerializedAs("bowlRenderer")]
    [SerializeField] SpriteRenderer baseRenderer;

    [SerializeField] SpriteRenderer foodRenderer;

    [Header("Visual Anchors")]
    [SerializeField] Transform foodAnchor;

    [Header("Recipes")]
    [SerializeField] Recipe[] knownRecipes;

    [Header("Snap Points")]
    [SerializeField] Transform[] customSnapPoints;

    [Header("Layering")]
    [SerializeField] int orderPerStep = 10;   // gap between steps, so multi-sprite prefabs don't collide

    RecipeTracker tracker;
    StepVisualizer visuals;

    bool completed;

    public Recipe CompletedRecipe { get; private set; }

    /// Cups return true, so a ReplaceWholePlate step swaps the cup's own sprite
    /// (e.g. empty mug -> full mug) instead of drawing a second image on top.
    protected virtual bool SwapsBaseSpriteOnReplace => false;

    protected virtual bool CanServeCompletedPrefix => false;

    void Awake()
    {
        tracker = new RecipeTracker(knownRecipes);
        visuals = new StepVisualizer(this, baseRenderer, foodRenderer, foodAnchor,
            customSnapPoints, orderPerStep, SwapsBaseSpriteOnReplace, false);
    }

    protected void SetBaseSprite(Sprite sprite)
    {
        if (baseRenderer)
            baseRenderer.sprite = sprite;
    }

    /// Dragged ingredients land here. Returning true tells the Ingredient it was used up.
    public bool TryAccept(Ingredient item)
    {
        if (item == null)
            return false;

        return TryAdd(item.data);
    }

    /// Machines (espresso machine, etc.) add ingredient data directly, with no Ingredient object.
    public bool TryAdd(IngredientData data)
    {
        if (completed || data == null)
            return false;

        if (!tracker.TryAdd(data, out Recipe recipe, out int stepIndex))
            return false;

        visuals.Apply(recipe.steps[stepIndex], stepIndex);
        CompletedRecipe = null;

        if (tracker.IsComplete(recipe))
        {
            completed = true;
            CompletedRecipe = recipe;
            OnRecipeComplete(recipe);
        }
        else if (CanServeCompletedPrefix &&
                 tracker.TryGetCompletedRecipe(out Recipe completedPrefix))
        {
            CompletedRecipe = completedPrefix;
        }

        return true;
    }

    protected virtual void OnRecipeComplete(Recipe recipe) { }

    public void ClearDish()
    {
        visuals.Clear();
        tracker.Clear();

        completed = false;
        CompletedRecipe = null;
    }
}
