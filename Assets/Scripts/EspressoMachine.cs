using System.Collections;
using UnityEngine;

public class EspressoMachine : MonoBehaviour
{
    [System.Serializable]
    public class CupOption
    {
        public CupDesign cup;
        [Tooltip("What this machine pours into that cup (e.g. Espresso Shot, Coffee).")]
        public IngredientData drink;
    }

    [Header("Drinks")]
    [SerializeField] CupOption[] drinks;
    [SerializeField] Transform cupSpot;
    [SerializeField] float snapDistance = 1.5f;

    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] string brewState = "Brew";
    [SerializeField] string idleState = "Idle";
    [SerializeField] float brewTimeWithoutAnimator = 2f;
    [SerializeField] GameObject progressBar;
    [SerializeField] UnityEngine.UI.Image timerFillImage;
    [SerializeField] AudioSource brewSound;

    bool busy;
    Cup cupInSpot;

    void Awake()
    {
        if (!cupSpot)
            Debug.LogError("ESPRESSO: Cup Spot is missing!", this);

        if (drinks == null || drinks.Length == 0)
            Debug.LogError("ESPRESSO: No cup -> drink options set up!", this);

        // Same as the toaster: sit in Idle until a cup arrives.
        // (Make Idle the default/orange state in the Animator window.)
        if (animator)
            animator.Play(idleState, 0, 0f);

        progressBar?.SetActive(false);
    }

    void Update()
    {
        if (busy && animator)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName(brewState))
                SetProgress(state.normalizedTime);
        }
        
    }

    void OnEnable()  => Draggable.AnyDropped += OnAnyDropped;
    void OnDisable() => Draggable.AnyDropped -= OnAnyDropped;

    IngredientData FindDrink(CupDesign design)
    {
        if (drinks == null || design == null)
            return null;

        foreach (CupOption option in drinks)
        {
            if (option != null && option.cup == design)
                return option.drink;
        }

        return null;
    }

    void OnAnyDropped(Draggable drag)
    {
        if (busy || drag == null || !cupSpot)
            return;

        Cup cup = drag.GetComponentInParent<Cup>();
        if (cup == null)
            return;

        float distance = Vector2.Distance(cup.transform.position, cupSpot.position);

        // The cup that's already here got moved: free the spot if it left.
        if (cup == cupInSpot)
        {
            if (distance > snapDistance)
                cupInSpot = null;

            return;
        }

        if (distance > snapDistance)
            return;

        if (cupInSpot != null)
        {
            Debug.Log("ESPRESSO: Spot already occupied.");
            return;
        }

        if (cup.CompletedRecipe != null)
        {
            Debug.Log("ESPRESSO: That cup is already full.");
            return;
        }

        IngredientData drink = FindDrink(cup.Design);

        if (drink == null)
        {
            string designName = cup.Design ? cup.Design.name : "(none)";
            Debug.Log($"ESPRESSO: No drink set up for cup design {designName}.", this);
            return;
        }

        StartCoroutine(Brew(cup, drag, drink));
    }

    IEnumerator Brew(Cup cup, Draggable drag, IngredientData drink)
    {
        busy = true;
        cupInSpot = cup;
        drag.canDrag = false;

        // Snap cup to machine
        Vector3 position = cupSpot.position;
        position.z = cup.transform.position.z;
        cup.transform.position = position;

        // Show progress bar
        SetProgress(0f);
        progressBar?.SetActive(true);
        brewSound?.Play();

        // Same animation no matter which cup
        if (animator)
        {
            yield return AnimatorWait.PlayAndWait(animator, brewState);
            animator.Play(idleState, 0, 0f);
        }
        else
        {
            yield return new WaitForSeconds(brewTimeWithoutAnimator);
        }

        brewSound?.Stop();
        SetProgress(1f);
        yield return new WaitForSeconds(0.2f);
        progressBar?.SetActive(false);

        if (cup != null && !cup.TryAdd(drink))
        {
            Debug.LogWarning(
                $"ESPRESSO: {cup.name} has no recipe that starts with {drink.name}. " +
                "Add one to the cup's Known Recipes.", cup);
        }
        if (cup != null)
        {
            foreach (SpriteRenderer sr in cup.GetComponentsInChildren<SpriteRenderer>(true))
                Debug.Log($"[Cup scale] {sr.name} sprite={(sr.sprite ? sr.sprite.name : "null")} " +
                        $"local={sr.transform.localScale} world={sr.transform.lossyScale} " +
                        $"bounds={sr.bounds.size}", sr);
        }

        if (drag != null)
            drag.canDrag = true;

        busy = false;
    }

    void OnDrawGizmosSelected()
    {
        if (!cupSpot) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(cupSpot.position, snapDistance);
    }

    void SetProgress(float p)
    {
        if (timerFillImage != null)
            timerFillImage.fillAmount = Mathf.Clamp01(p);
    }
}
