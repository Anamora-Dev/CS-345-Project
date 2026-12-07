using System.Collections;
using UnityEngine;

public class Toaster : MonoBehaviour, IDropTarget
{
    [System.Serializable]
    public class BreadOption
    {
        public IngredientData rawBread;
        public Ingredient toastedPrefab;

        [Tooltip("Animator state that shows THIS bread sliding into the slots.")]
        public string toastState = "ToastWhite";
    }

    [Header("Breads")]
    [SerializeField] BreadOption[] breads;
    [SerializeField] Transform breadSpot;

    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] string idleState = "Idle";

    bool busy;

    void Awake()
    {
        if (!animator)
            Debug.LogError("Toaster needs an Animator.", this);

        if (!breadSpot)
            Debug.LogError("Toaster needs a Bread Spot.", this);

        if (breads == null || breads.Length == 0)
            Debug.LogError("Toaster has no breads set up.", this);

        if (animator)
            animator.Play(idleState, 0, 0f);
    }

    BreadOption FindOption(IngredientData data)
    {
        if (breads == null || data == null)
            return null;

        foreach (BreadOption option in breads)
        {
            if (option != null && option.rawBread == data)
                return option;
        }

        return null;
    }

    public bool TryAccept(Ingredient item)
    {
        if (busy || item == null || !animator || !breadSpot)
            return false;

        BreadOption option = FindOption(item.data);

        // Not a bread this toaster knows about
        if (option == null || !option.toastedPrefab)
            return false;

        // Keep the raw bread alive during the animation
        item.KeepAfterAccept();

        busy = true;
        StartCoroutine(Toast(item, option));

        return true;
    }

    IEnumerator Toast(Ingredient item, BreadOption option)
    {
        if (item.TryGetComponent(out Draggable drag))
            drag.canDrag = false;

        // Hide raw bread (the animation shows it instead)
        if (item.TryGetComponent(out SpriteRenderer sr))
            sr.enabled = false;

        float z = item.transform.position.z;
        item.transform.position = new Vector3(breadSpot.position.x, breadSpot.position.y, z);

        // Bread-specific animation
        yield return AnimatorWait.PlayAndWait(animator, option.toastState);

        // Spawn the matching toasted bread
        Vector3 spawnPosition = new Vector3(breadSpot.position.x, breadSpot.position.y, z);
        Ingredient toasted = Instantiate(option.toastedPrefab, spawnPosition, Quaternion.identity);

        if (toasted.TryGetComponent(out Draggable newDrag))
            newDrag.canDrag = true;

        Destroy(item.gameObject);

        animator.Play(idleState, 0, 0f);
        busy = false;
    }
}
