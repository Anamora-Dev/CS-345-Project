using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TicketRail : MonoBehaviour
{
    public GameObject ticketPrefab;
    [SerializeField] private RectTransform ticketContainer;
    [SerializeField] private RectTransform pinContainer;
    [SerializeField] private Customers customers;
    [SerializeField] private Collider2D[] counterTrayDropZones;
    [SerializeField] private AudioClip snapSound;

    private readonly Dictionary<int, GameObject> tickets = new Dictionary<int, GameObject>();
    private readonly Dictionary<TicketView, RectTransform> ticketPins =
        new Dictionary<TicketView, RectTransform>();
    private readonly Dictionary<TicketView, int> ticketCustomers =
        new Dictionary<TicketView, int>();
    private readonly List<RectTransform> railPins = new List<RectTransform>();
    private AudioSource railAudioSource;

    private void Awake()
    {
        railAudioSource = GetComponent<AudioSource>();
        if (railAudioSource == null)
            railAudioSource = gameObject.AddComponent<AudioSource>();

        railAudioSource.playOnAwake = false;
        railAudioSource.loop = false;
        railAudioSource.spatialBlend = 0f;

        if (ticketContainer == null)
            ticketContainer = transform as RectTransform;

        if (pinContainer == null) return;

        for (int i = 0; i < pinContainer.childCount; i++)
        {
            RectTransform pin = pinContainer.GetChild(i) as RectTransform;
            Graphic pinGraphic = pin != null ? pin.GetComponent<Graphic>() : null;
            if (pinGraphic == null) continue;

            pinGraphic.raycastTarget = false;
            railPins.Add(pin);
        }

        if (customers == null)
            Debug.LogError("TicketRail needs the active Customers component for serving.", this);
        if (counterTrayDropZones == null || counterTrayDropZones.Length == 0)
            Debug.LogError("TicketRail needs the counter tray DropZone colliders assigned.", this);
        else
        {
            foreach (Collider2D dropZone in counterTrayDropZones)
            {
                if (dropZone == null)
                    Debug.LogError("TicketRail has an unassigned counter tray DropZone.", this);
            }
        }
    }

    private void OnEnable()
    {
        Draggable.AnyDragStarted += HandleDragStarted;
        Draggable.AnyDropped += HandleDroppedObject;
    }

    private void OnDisable()
    {
        Draggable.AnyDragStarted -= HandleDragStarted;
        Draggable.AnyDropped -= HandleDroppedObject;
    }

    public bool HasTicket(int slot)
    {
        return tickets.ContainsKey(slot) && tickets[slot] != null;
    }

    public bool AddTicket(int slot, CustomerBehavior customer)
    {
        if (HasTicket(slot)) return true;
        if (ticketPrefab == null || customer == null)
        {
            Debug.LogError("TicketRail needs a ticket prefab and customer order.");
            return false;
        }

        TicketView ticketView = ticketPrefab.GetComponent<TicketView>();
        if (ticketView == null)
        {
            Debug.LogError("TicketRail's ticket prefab must have a TicketView component.");
            return false;
        }

        if (customer.orderEntries == null || customer.orderEntries.Length == 0)
        {
            Debug.LogError($"Customer order #{customer.orderNumber:0000} has no items.");
            return false;
        }

        if (ticketContainer == null || pinContainer == null || railPins.Count == 0)
        {
            Debug.LogError("TicketRail needs a ticket drop area and at least one UI pin.");
            return false;
        }

        RectTransform pinForTicket = FindAvailablePin();
        if (pinForTicket == null)
        {
            Debug.LogWarning("No empty nail pins are available for another ticket.");
            return false;
        }

        GameObject ticket = Instantiate(ticketPrefab, pinContainer, false);
        RectTransform ticketRect = ticket.transform as RectTransform;
        ticketView = ticket.GetComponent<TicketView>();
        if (ticketRect == null ||
            !ticketView.SetupRecipeReceipt(customer.orderNumber, customer.orderEntries))
        {
            if (ticketRect == null)
                Debug.LogError("TicketRail's ticket prefab must have a RectTransform.");
            Destroy(ticket);
            return false;
        }

        tickets[slot] = ticket;
        ticketPins[ticketView] = pinForTicket;
        ticketCustomers[ticketView] = slot;
        Canvas.ForceUpdateCanvases();
        PositionTicketAtPin(ticketRect, pinForTicket);
        pinForTicket.SetAsLastSibling();
        PlaySnapSound();
        return true;
    }

    private RectTransform FindAvailablePin()
    {
        foreach (RectTransform pin in railPins)
        {
            if (!ticketPins.ContainsValue(pin))
                return pin;
        }
        return null;
    }

    public void RemoveTicket(int slot)
    {
        if (!tickets.ContainsKey(slot)) return;
        if (tickets[slot] != null)
        {
            TicketView ticketView = tickets[slot].GetComponent<TicketView>();
            if (ticketView != null)
            {
                ticketPins.Remove(ticketView);
                ticketCustomers.Remove(ticketView);
            }
            Destroy(tickets[slot]);
        }
        tickets.Remove(slot);
    }

    private void HandleDroppedObject(Draggable draggable)
    {
        if (draggable == null || ticketContainer == null || pinContainer == null) return;

        TicketView ticket = draggable.GetComponent<TicketView>();
        if (ticket == null || !ticketPins.TryGetValue(ticket, out RectTransform assignedPin))
            return;

        Canvas canvas = ticketContainer.GetComponentInParent<Canvas>();
        Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
        Camera eventCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera
            : null;
        Vector2 ticketScreenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, ticket.transform.position);
        if (RectTransformUtility.RectangleContainsScreenPoint(ticketContainer, ticketScreenPoint, eventCamera))
        {
            ticket.transform.SetParent(pinContainer, false);
            RectTransform ticketRect = ticket.transform as RectTransform;
            if (ticketRect != null)
                PositionTicketAtPin(ticketRect, assignedPin);

            assignedPin.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            PlaySnapSound();
            return;
        }

        ticket.SetExpanded(false);

        if (!ticketCustomers.TryGetValue(ticket, out int customerId))
            return;

        if (TryGetCounterTrayAtScreenPosition(draggable.LastDropScreenPosition, out Collider2D dropZone))
        {
            List<Dish> dishes = FindDishes(dropZone);
            bool orderMatched = OrdersMatch(ticket.OrderedItems, dishes);
            if (customers != null && customers.TryServeOrder(customerId, orderMatched))
            {
                foreach (Dish servedDish in dishes)
                    Destroy(servedDish.gameObject);

                RemoveTicket(customerId);
                return;
            }
        }
    }

    private void HandleDragStarted(Draggable draggable)
    {
        if (draggable == null) return;

        TicketView ticket = draggable.GetComponent<TicketView>();
        if (ticket != null && ticket.IsExpanded && ticketPins.ContainsKey(ticket))
            ticket.Toggle();
    }

    private void PlaySnapSound()
    {
        if (snapSound != null && railAudioSource != null)
            railAudioSource.PlayOneShot(snapSound);
    }

    private bool TryGetCounterTrayAtScreenPosition(
        Vector2 screenPosition,
        out Collider2D dropZone)
    {
        dropZone = null;

        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("A Main Camera is required to serve orders on the counter trays.", this);
            return false;
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);
        if (Mathf.Approximately(ray.direction.z, 0f))
            return false;

        float distance = -ray.origin.z / ray.direction.z;
        if (distance < 0f)
            return false;

        Vector3 point = ray.GetPoint(distance);
        Vector2 worldPoint = new Vector2(point.x, point.y);

        foreach (Collider2D candidate in counterTrayDropZones)
        {
            if (candidate != null && ContainsPoint2D(GetCounterTrayBounds(candidate), worldPoint))
            {
                dropZone = candidate;
                return true;
            }
        }

        return false;
    }

    private static List<Dish> FindDishes(Collider2D dropZone)
    {
        List<Dish> dishes = new List<Dish>();
        HashSet<Dish> foundDishes = new HashSet<Dish>();

        Bounds trayBounds = GetCounterTrayBounds(dropZone);
        Collider2D[] overlaps = Physics2D.OverlapAreaAll(trayBounds.min, trayBounds.max);
        foreach (Collider2D overlap in overlaps)
        {
            Dish dish = overlap != null ? overlap.GetComponentInParent<Dish>() : null;
            Collider2D dishCollider = dish != null ? dish.GetComponent<Collider2D>() : null;
            if (dish == null || dishCollider == null ||
                !ContainsPoint2D(trayBounds, dishCollider.bounds.center))
                continue;

            if (foundDishes.Add(dish))
                dishes.Add(dish);
        }

        return dishes;
    }

    private static Bounds GetCounterTrayBounds(Collider2D dropZone)
    {
        SpriteRenderer trayRenderer = dropZone.GetComponentInParent<SpriteRenderer>();
        return trayRenderer != null ? trayRenderer.bounds : dropZone.bounds;
    }

    private static bool ContainsPoint2D(Bounds bounds, Vector2 point)
    {
        return point.x >= bounds.min.x && point.x <= bounds.max.x &&
               point.y >= bounds.min.y && point.y <= bounds.max.y;
    }

    // Each served dish must match one ordered item's plate/bowl recipe, with nothing left over.
    private static bool OrdersMatch(IReadOnlyList<MenuEntry> orderedItems, List<Dish> dishes)
    {
        if (orderedItems == null || orderedItems.Count != dishes.Count)
            return false;

        List<MenuEntry> unmatched = new List<MenuEntry>(orderedItems);
        foreach (Dish dish in dishes)
        {
            int matchIndex = unmatched.FindIndex(entry => entry != null && entry.recipe == dish.CompletedRecipe);
            if (matchIndex < 0)
                return false;

            unmatched.RemoveAt(matchIndex);
        }

        return unmatched.Count == 0;
    }

    private static void PositionTicketAtPin(RectTransform ticket, RectTransform pin)
    {
        ticket.position = pin.TransformPoint(pin.rect.center);
    }
}