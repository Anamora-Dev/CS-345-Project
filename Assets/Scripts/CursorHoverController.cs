using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CursorHoverController : MonoBehaviour
{
    private enum CursorState
    {
        Unset,
        Normal,
        Hover,
        Pressed
    }

    private static CursorHoverController instance;

    private readonly List<RaycastResult> uiHits = new();
    private Texture2D normalCursor;
    private Texture2D hoverCursor;
    private Texture2D pressedCursor;
    private EventSystem cachedEventSystem;
    private PointerEventData pointerEventData;
    private CursorState currentState = CursorState.Unset;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateController()
    {
        if (instance != null)
            return;

        GameObject controller = new GameObject(nameof(CursorHoverController));
        DontDestroyOnLoad(controller);
        instance = controller.AddComponent<CursorHoverController>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        normalCursor = LoadCursorTexture("Cursors/cursor_normal");
        hoverCursor = LoadCursorTexture("Cursors/cursor_hover");
        pressedCursor = LoadCursorTexture("Cursors/cursor_pressed");

        if (normalCursor == null || hoverCursor == null || pressedCursor == null)
        {
            Debug.LogError(
                "Cursor textures are missing. Add cursor_normal, cursor_hover, and cursor_pressed under Assets/Resources/Cursors.",
                this);
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            return;
        }

        normalCursor.filterMode = FilterMode.Point;
        hoverCursor.filterMode = FilterMode.Point;
        pressedCursor.filterMode = FilterMode.Point;

        Cursor.visible = true;
        SetCursorState(CursorState.Normal);
    }

    private void Update()
    {
        if (normalCursor == null)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            SetCursorState(CursorState.Normal);
            return;
        }

        bool hovering = IsOverClickable(mouse.position.ReadValue());
        CursorState state = !hovering
            ? CursorState.Normal
            : mouse.leftButton.isPressed
                ? CursorState.Pressed
                : CursorState.Hover;

        SetCursorState(state);
    }

    private bool IsOverClickable(Vector2 screenPosition)
    {
        bool blocksWorld = false;
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem != null)
        {
            if (eventSystem != cachedEventSystem)
            {
                cachedEventSystem = eventSystem;
                pointerEventData = new PointerEventData(eventSystem);
            }

            pointerEventData.position = screenPosition;
            uiHits.Clear();
            eventSystem.RaycastAll(pointerEventData, uiHits);

            foreach (RaycastResult hit in uiHits)
            {
                if (hit.gameObject == null)
                    continue;

                if (hit.module is GraphicRaycaster)
                {
                    blocksWorld = true;
                    if (IsClickableUI(hit.gameObject))
                        return true;
                }
            }
        }

        if (blocksWorld)
            return false;

        Camera camera = Camera.main;
        if (camera == null)
            return false;

        Vector2 worldPosition = camera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, 0f));

        foreach (Collider2D hit in Physics2D.OverlapPointAll(worldPosition))
        {
            if (hit == null || !hit.enabled || !hit.gameObject.activeInHierarchy)
                continue;

            Draggable draggable = hit.GetComponentInParent<Draggable>();
            if (draggable != null && draggable.canDrag)
                return true;

            ICursorHoverTarget target = hit.GetComponentInParent<ICursorHoverTarget>();
            if (target is Behaviour targetBehaviour &&
                targetBehaviour.isActiveAndEnabled &&
                target.IsCursorInteractable)
                return true;
        }

        return false;
    }

    private static bool IsClickableUI(GameObject hitObject)
    {
        Selectable selectable = hitObject.GetComponentInParent<Selectable>();
        if (selectable != null)
            return selectable.IsInteractable();

        Draggable draggable = hitObject.GetComponentInParent<Draggable>();
        if (draggable != null && draggable.canDrag)
            return true;

        return ExecuteEvents.GetEventHandler<IPointerClickHandler>(hitObject) != null ||
               ExecuteEvents.GetEventHandler<IBeginDragHandler>(hitObject) != null;
    }

    private static Texture2D LoadCursorTexture(string resourcePath)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        return sprite != null
            ? sprite.texture
            : Resources.Load<Texture2D>(resourcePath);
    }

    private void SetCursorState(CursorState state)
    {
        if (currentState == state)
            return;

        currentState = state;
        Texture2D texture;
        Vector2 hotspot;

        switch (state)
        {
            case CursorState.Hover:
                texture = hoverCursor;
                hotspot = new Vector2(22f, 2f);
                break;
            case CursorState.Pressed:
                texture = pressedCursor;
                hotspot = new Vector2(34f, 17f);
                break;
            default:
                texture = normalCursor;
                hotspot = new Vector2(2f, 2f);
                break;
        }

        Cursor.SetCursor(texture, hotspot, CursorMode.Auto);
        Cursor.visible = true;
    }
}
