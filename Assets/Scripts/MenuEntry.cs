using UnityEngine;

/// Something a customer can order: what shows on the menu, the ticket and in the
/// Recipes app. Points at the plate/bowl Recipe that builds it.
/// One asset per variant (e.g. Coffee Black, Coffee Oat Milk).
[CreateAssetMenu(menuName = "Food/Menu Entry")]
public class MenuEntry : ScriptableObject
{
    [Tooltip("The plate or bowl recipe that builds this item.")]
    public Recipe recipe;
    [Header("Additional Unlocked Ingredients")]
    public IngredientData[] additionalIngredients;

    [Header("Recipes App")]
    public string displayName;
    public Sprite listIcon;               // finished dish, shown in the list
    [Tooltip("Prep rows shown above the assembly row")]
    public GuideLine[] guideLines;
    public bool showAssemblyRow = true;

    [Header("Ticket")]
    public Sprite ticketIcon;
    [Tooltip("One line each on the ticket, e.g. Black / Oat milk")]
    public string[] ticketSpecs;
    [Tooltip("Expected time in seconds to make this item for a ticket.")]
    public float expectedPrepTime = 15f;

    [Header("Customer Menu")]
    [Min(0f)]
    public float menuPrice;
}

[System.Serializable]
public struct GuideLine
{
    [Tooltip("Tool or station shown as text, e.g. Pan, Knife, Toaster")]
    public string tool;
    [Tooltip("Food sprites only, shown left to right")]
    public Sprite[] icons;
}
