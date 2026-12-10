
using UnityEngine;
using UnityEngine.InputSystem;

/// One spawner for everything (fridge shelf, cabinet, basil plant, etc.).
[RequireComponent(typeof(Collider2D))]
public class Spawner : MonoBehaviour, ICursorHoverTarget
{
    [SerializeField] Ingredient prefab;
    [SerializeField] InventoryItem inventoryItem;

    [Tooltip("Optional: the door this spawner sits behind.")]
    [SerializeField] Door door;

    public bool interactable = true;

    Camera cam;
    Collider2D col;
    SpriteRenderer spriteRenderer;

    public bool IsCursorInteractable =>
        interactable && col != null && col.enabled && prefab != null &&
        (door == null || (door.IsOpen && !door.JustOpened)) &&
        RecipeBook.Instance != null && prefab.data != null &&
        RecipeBook.Instance.IsIngredientUnlocked(prefab.data) &&
        (inventoryItem == null ||
         (InventoryManager.Instance != null &&
          InventoryManager.Instance.GetStock(inventoryItem) > 0));

    void Awake()
    {
        cam = Camera.main;
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnStockChanged += HandleStockChanged;

        SubscribeToRecipeBook();
    }

    void Start()
    {
        // Retry subscription after all scene objects have initialized.
        SubscribeToRecipeBook();
        UpdateAppearance();
    }

    void OnDisable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnStockChanged -= HandleStockChanged;

        if (RecipeBook.Instance != null)
            RecipeBook.Instance.OnChanged -= UpdateAppearance;
    }

    void HandleStockChanged(InventoryItem item, int amount)
    {
        if (item == inventoryItem)
            UpdateAppearance();
    }

    void Update()
    {
        if (!interactable || Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (door != null && (!door.IsOpen || door.JustOpened))
            return;

        Vector3 w = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        w.z = prefab.transform.position.z;

        if (!HitsMe(w))
            return;

        // Check progression unlock.
        if (RecipeBook.Instance == null ||
            !RecipeBook.Instance.IsIngredientUnlocked(prefab.data))
        {
            return;
        }

        // Consume inventory if assigned.
        if (inventoryItem != null)
        {
            if (InventoryManager.Instance == null)
            {
                Debug.LogError("InventoryManager not found!", this);
                return;
            }

            if (prefab.data != inventoryItem.ingredient)
            {
                Debug.LogError("Spawner ingredient doesn't match its InventoryItem!", this);
                return;
            }

            if (!InventoryManager.Instance.TryConsume(inventoryItem))
                return;
        }

        Ingredient item = Instantiate(prefab, w, Quaternion.identity);

        item.transform.localScale = prefab.transform.localScale;
        item.discardIfRejected = true;
        item.GetComponent<Draggable>().BeginDrag();

        UpdateAppearance();
    }

    void SubscribeToRecipeBook()
    {
        if (RecipeBook.Instance != null)
        {
            RecipeBook.Instance.OnChanged -= UpdateAppearance;
            RecipeBook.Instance.OnChanged += UpdateAppearance;
        }
    }

    void UpdateAppearance()
    {
        if (spriteRenderer == null || prefab == null)
            return;

        bool unlocked = RecipeBook.Instance != null &&
                        RecipeBook.Instance.IsIngredientUnlocked(prefab.data);

        if (!unlocked)
        {
            spriteRenderer.color = Color.black;
            return;
        }

        if (inventoryItem == null || InventoryManager.Instance == null)
        {
            spriteRenderer.color = Color.white;
            return;
        }

        bool hasStock = InventoryManager.Instance.GetStock(inventoryItem) > 0;

        spriteRenderer.color = hasStock
            ? Color.white
            : new Color(0.5f, 0.5f, 0.5f, 0.5f);
    }

    bool HitsMe(Vector3 p)
    {
        foreach (Collider2D c in Physics2D.OverlapPointAll(p))
        {
            if (c == col)
                return true;
        }

        return false;
    }
}
