
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Draggable), typeof(Collider2D))]
public class Kettle : MonoBehaviour
{
    enum State { Idle, Heating, Ready }

    [Header("Water")]
    [SerializeField] IngredientData boilingWater;
    [SerializeField] int servings = 4;

    [Header("Timing")]
    [SerializeField] float heatTime = 5f;
    [SerializeField] float slowBubbleSpeed = 1f;
    [SerializeField] float fastBubbleSpeed = 2.5f;

    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] string idleState = "Idle";
    [SerializeField] string boilState = "Boiling";

    [Header("Pouring")]
    [SerializeField] Transform pourPoint;
    [SerializeField] bool returnHomeAfterDrop = true;

    State state = State.Idle;
    int servingsLeft;

    Draggable drag;
    Collider2D col;
    Camera cam;

    public int ServingsLeft => servingsLeft;
    public bool IsReady => state == State.Ready;

    void Awake()
    {
        drag = GetComponent<Draggable>();
        col = GetComponent<Collider2D>();
        cam = Camera.main;

        SetIdle();

        if (!boilingWater)
            Debug.LogError("Kettle: Boiling Water IngredientData is missing!", this);
    }

    void OnEnable()
    {
        drag.Dropped += OnDropped;
    }

    void OnDisable()
    {
        drag.Dropped -= OnDropped;
    }

    void Update()
    {
        if (state != State.Idle)
            return;

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (!cam)
            cam = Camera.main;

        if (!cam)
            return;

        Vector2 mousePosition = cam.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        Debug.Log($"Kettle: {name} | Mouse: {mousePosition} | Collider bounds: {col.bounds}");

        if (HitsMe(mousePosition))
        {
            Debug.Log("HIT KETTLE: " + name);
            StartCoroutine(Boil());
        }
    }

    bool HitsMe(Vector3 position)
    {
        return col.OverlapPoint(position);
    }

    IEnumerator Boil()
    {
        state = State.Heating;
        drag.canDrag = false;

        if (animator)
        {
            Debug.Log("Playing boiling animation: " + boilState);

            animator.speed = slowBubbleSpeed;
            animator.Play("Base Layer.Boiling", 0, 0f);
        }
        else
        {
            Debug.LogError("Kettle Animator is missing!");
        }

        yield return new WaitForSeconds(heatTime);

        servingsLeft = servings;
        state = State.Ready;
        drag.canDrag = true;

        if (animator)
            animator.speed = fastBubbleSpeed;
    }

    void OnDropped(Draggable d)
    {
        if (state == State.Ready && boilingWater)
        {
            Vector2 point = pourPoint
                ? (Vector2)pourPoint.position
                : (Vector2)transform.position;

            foreach (Collider2D hit in Physics2D.OverlapPointAll(point))
            {
                Cup cup = hit.GetComponentInParent<Cup>();

                if (cup == null)
                    continue;

                if (cup.TryAdd(boilingWater))
                {
                    servingsLeft--;

                    if (servingsLeft <= 0)
                        SetIdle();

                    break;
                }
            }
        }

        if (returnHomeAfterDrop)
            transform.position = drag.HomePosition;
    }

    void SetIdle()
    {
        state = State.Idle;
        servingsLeft = 0;

        if (drag)
            drag.canDrag = false;

        if (animator)
        {
            animator.speed = 1f;
            animator.Play(idleState, 0, 0f);
        }
    }
}
