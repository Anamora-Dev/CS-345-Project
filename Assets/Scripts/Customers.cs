using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum CustomerMood
{
    Default,
    Annoyed,
    Angry
}

public class Customers : MonoBehaviour
{
    public event System.Action<int, bool> OrderServed;

    [Header("Queue positions")]
    [SerializeField] private RectTransform orderFrontPoint;
    [SerializeField] private RectTransform orderNextPoint;
    [SerializeField] private RectTransform pickupFrontPoint;
    [SerializeField] private RectTransform pickupNextPoint;
    [SerializeField] private RectTransform customerEntrance;
    [SerializeField] private RectTransform customerExit;

    [Header("Arrival timing")]
    [SerializeField] private float firstCustomerDelay = 1f;
    [SerializeField] private float minSpawnInterval = 20f;
    [SerializeField] private float maxSpawnInterval = 30f;

    public GameObject customer;
    public CustomerAppearance[] customerAppearances;
    public Sprite[] foodSprites;
    public RectTransform gameArea;
    public float speed = 300f;
    public ReceiptUI receiptUI;
    public string[] foodNames;
    public float[] foodPrices;
    public TicketRail ticketRail;

    [Header("Order audio")]
    [SerializeField] private AudioClip mismatchSound;
    [SerializeField] private AudioClip paymentSound;

    private readonly Dictionary<int, GameObject> spawnedCustomers = new Dictionary<int, GameObject>();
    private readonly List<int> orderQueue = new List<int>();
    private readonly List<int> pickupQueue = new List<int>();
    private readonly HashSet<int> leavingCustomers = new HashSet<int>();
    private AudioSource orderAudioSource;

    private int nextCustomerId = 1;
    private int nextOrderNumber = 1;
    private Vector2 orderFrontPosition;
    private Vector2 orderSpacing;
    private Vector2 pickupFrontPosition;
    private Vector2 pickupSpacing;
    private Vector2 entrancePosition;
    private Vector2 exitPosition;

    private void Awake()
    {
        orderAudioSource = GetComponent<AudioSource>();
        if (orderAudioSource == null)
            orderAudioSource = gameObject.AddComponent<AudioSource>();

        orderAudioSource.playOnAwake = false;
        orderAudioSource.loop = false;
        orderAudioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("Customers needs an active GameManager to determine when the day ends.", this);
            enabled = false;
            return;
        }

        StartCoroutine(SpawnCustomerCoroutine());
    }

    private bool ValidateSetup()
    {
        if (gameArea == null || customer == null)
        {
            Debug.LogError("Customers needs a game area and customer prefab.", this);
            return false;
        }

        if (customerAppearances == null || customerAppearances.Length == 0)
        {
            Debug.LogError("Customers needs at least one customer appearance.", this);
            return false;
        }

        RecipeBook book = RecipeBook.Instance;
        if (book == null || book.Database == null || book.UnlockedCount == 0)
        {
            Debug.LogError("Customers needs a RecipeBook in the scene with a MenuDatabase and at least one unlocked item.", this);
            return false;
        }

        bool validMenu = true;
        foreach (MenuEntry entry in book.All)
        {
            if (entry == null)
            {
                Debug.LogError("MenuDatabase contains an empty menu entry.", book.Database);
                validMenu = false;
                continue;
            }

            if (!book.IsUnlocked(entry))
                continue;

            if (entry.recipe == null)
            {
                Debug.LogError("Menu entry '" + entry.name + "' needs its plate/bowl Recipe assigned.", entry);
                validMenu = false;
            }
            if (string.IsNullOrWhiteSpace(entry.displayName))
            {
                Debug.LogError("Menu entry '" + entry.name + "' needs a display name.", entry);
                validMenu = false;
            }
            if (entry.menuPrice <= 0f)
            {
                Debug.LogError("Menu entry '" + entry.name + "' needs a menu price greater than zero.", entry);
                validMenu = false;
            }
            if (GetIcon(entry) == null)
            {
                Debug.LogError("Menu entry '" + entry.name + "' needs a ticket icon or list icon.", entry);
                validMenu = false;
            }
        }

        if (!validMenu)
            return false;

        if (orderFrontPoint == null || orderNextPoint == null ||
            pickupFrontPoint == null || pickupNextPoint == null ||
            customerEntrance == null || customerExit == null)
        {
            Debug.LogError("Customers needs all six queue position markers assigned.", this);
            return false;
        }

        entrancePosition = GetMarkerPosition(customerEntrance);
        exitPosition = GetMarkerPosition(customerExit);
        orderFrontPosition = new Vector2(GetMarkerPosition(orderFrontPoint).x, entrancePosition.y);
        orderSpacing = new Vector2(GetMarkerPosition(orderNextPoint).x - orderFrontPosition.x, 0f);
        pickupFrontPosition = new Vector2(GetMarkerPosition(pickupFrontPoint).x, entrancePosition.y);
        pickupSpacing = new Vector2(GetMarkerPosition(pickupNextPoint).x - pickupFrontPosition.x, 0f);

        if (Mathf.Abs(orderSpacing.x) < 1f || Mathf.Abs(pickupSpacing.x) < 1f)
        {
            Debug.LogError("Each queue's Front and Next markers must have different X positions.", this);
            return false;
        }

        if (speed <= 0f)
        {
            Debug.LogError("Customers speed must be greater than zero.", this);
            return false;
        }

        return true;
    }

    private Vector2 GetMarkerPosition(RectTransform marker)
    {
        Vector3 localPosition = gameArea.InverseTransformPoint(marker.position);
        return new Vector2(localPosition.x, localPosition.y);
    }

    private IEnumerator SpawnCustomerCoroutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, firstCustomerDelay));

        while (true)
        {
            if (GameManager.Instance == null || GameManager.Instance.IsDayEnding)
                yield break;

            SpawnCustomer();

            int currentDay = Mathf.Clamp(GameManager.Instance.CurrentDay, 1, 60);
            float baseMinimum = Mathf.Max(0.1f, minSpawnInterval);
            float baseMaximum = Mathf.Max(baseMinimum, maxSpawnInterval);
            float minimum = baseMinimum;
            float maximum = baseMaximum;

            if (currentDay > 20 && currentDay <= 40)
            {
                minimum = baseMinimum * 0.5f;
                maximum = baseMaximum * 0.5f;
            }
            else if (currentDay > 40)
            {
                float progress = Mathf.InverseLerp(40f, 60f, currentDay);
                minimum = Mathf.Lerp(baseMinimum * 0.5f, 4.5f, progress);
                maximum = Mathf.Lerp(baseMaximum * 0.5f, 5.5f, progress);
            }

            yield return new WaitForSeconds(Random.Range(minimum, maximum));
        }
    }

    private bool SpawnCustomer()
    {
        GameObject newCustomer = Instantiate(customer, gameArea, false);
        CustomerBehavior behavior = newCustomer.GetComponent<CustomerBehavior>();
        RectTransform customerRect = newCustomer.GetComponent<RectTransform>();

        if (behavior == null || customerRect == null)
        {
            Debug.LogError("The customer prefab needs CustomerBehavior and RectTransform components.", this);
            Destroy(newCustomer);
            return false;
        }

        CustomerAppearance appearance = customerAppearances[Random.Range(0, customerAppearances.Length)];
        if (appearance == null)
        {
            Debug.LogError("Customers contains an empty customer appearance entry.", this);
            Destroy(newCustomer);
            return false;
        }

        behavior.Initialize(appearance);
        foreach (Graphic graphic in newCustomer.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        int customerId = nextCustomerId++;
        customerRect.localPosition = new Vector3(entrancePosition.x, entrancePosition.y, 0f);
        spawnedCustomers.Add(customerId, newCustomer);
        orderQueue.Add(customerId);
        return true;
    }

    private void Update()
    {
        UpdateLeavingCustomers();
        UpdateQueue(orderQueue, orderFrontPosition, orderSpacing, true);
        UpdateQueue(pickupQueue, pickupFrontPosition, pickupSpacing, false);
        SortCustomersByQueueOrder();
    }

    private void SortCustomersByQueueOrder()
    {
        SortQueueBackToFront(orderQueue);
        SortQueueBackToFront(pickupQueue);
    }

    private void SortQueueBackToFront(List<int> queue)
    {
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            if (spawnedCustomers.TryGetValue(queue[i], out GameObject customerObject) && customerObject != null)
                customerObject.transform.SetAsLastSibling();
        }
    }

    private void UpdateQueue(List<int> queue, Vector2 frontPosition, Vector2 spacing, bool isOrderQueue)
    {
        for (int i = 0; i < queue.Count; i++)
        {
            int customerId = queue[i];
            if (!TryGetCustomer(customerId, out GameObject customerObject, out CustomerBehavior behavior))
            {
                queue.RemoveAt(i--);
                continue;
            }

            if (behavior.State == CustomerState.Leaving)
                continue;

            bool arrived = MoveCustomer(customerObject, frontPosition + spacing * i);
            if (isOrderQueue)
            {
                if (arrived)
                    behavior.ReachOrderQueuePosition();

                if (!arrived || i != 0)
                {
                    HideCustomerBubble(customerObject);
                    continue;
                }

                if (behavior.State == CustomerState.WaitingToOrder)
                    ShowCustomerOrder(customerId, customerObject, behavior);
            }
            else if (arrived)
            {
                behavior.ReachPickupQueuePosition();
            }
        }
    }

    private void UpdateLeavingCustomers()
    {
        List<int> activeIds = new List<int>(spawnedCustomers.Keys);
        foreach (int customerId in activeIds)
        {
            if (!TryGetCustomer(customerId, out GameObject customerObject, out CustomerBehavior behavior) ||
                behavior.State != CustomerState.Leaving)
                continue;

            if (leavingCustomers.Add(customerId))
            {
                HideCustomerBubble(customerObject);
                orderQueue.Remove(customerId);
                pickupQueue.Remove(customerId);
            }

            if (MoveCustomer(customerObject, exitPosition))
                customerLeave(customerId);
        }
    }

    private bool MoveCustomer(GameObject customerObject, Vector2 targetPosition)
    {
        RectTransform customerRect = customerObject.GetComponent<RectTransform>();
        if (customerRect == null)
        {
            Debug.LogError("A spawned customer is missing its RectTransform.", customerObject);
            return false;
        }

        Vector3 current = customerRect.localPosition;
        float nextX = Mathf.MoveTowards(current.x, targetPosition.x, speed * Time.deltaTime);
        customerRect.localPosition = new Vector3(nextX, current.y, current.z);

        return Mathf.Abs(nextX - targetPosition.x) < 0.1f;
    }

    private bool TryGetCustomer(int customerId, out GameObject customerObject, out CustomerBehavior behavior)
    {
        if (spawnedCustomers.TryGetValue(customerId, out customerObject) && customerObject != null)
        {
            behavior = customerObject.GetComponent<CustomerBehavior>();
            if (behavior != null)
                return true;
        }

        Debug.LogWarning("A customer queue entry no longer has a live CustomerBehavior.", this);
        behavior = null;
        return false;
    }

    private void ShowCustomerOrder(int customerId, GameObject customerObject, CustomerBehavior behavior)
    {
        if (behavior.OrderAccepted)
            return;

        Transform bubbleTransform = customerObject.transform.Find("ChatBubble");
        if (bubbleTransform == null)
        {
            Debug.LogError("The customer prefab is missing its ChatBubble.", customerObject);
            return;
        }

        if (behavior.orderNumber == 0)
        {
            Transform food1 = bubbleTransform.Find("Food1");
            Transform food2 = bubbleTransform.Find("Food2");
            Image foodImage1 = food1 != null ? food1.GetComponent<Image>() : null;
            Image foodImage2 = food2 != null ? food2.GetComponent<Image>() : null;
            if (foodImage1 == null || foodImage2 == null)
            {
                Debug.LogError("The customer ChatBubble needs Food1 and Food2 Images.", bubbleTransform);
                return;
            }

            int currentDay = GameManager.Instance.CurrentDay;
            int itemCount = currentDay <= 5 ? 1 : Random.Range(1, 3);
            MenuEntry[] orderEntries = new MenuEntry[itemCount];
            for (int i = 0; i < orderEntries.Length; i++)
            {
                orderEntries[i] = RecipeBook.Instance.PickWeighted(0); // TODO: pass the current location index
                if (orderEntries[i] == null)
                {
                    Debug.LogError("RecipeBook could not choose a menu entry for the customer order.", this);
                    return;
                }
            }

            foodImage1.sprite = GetIcon(orderEntries[0]);
            foodImage2.sprite = orderEntries.Length > 1 ? GetIcon(orderEntries[1]) : null;
            if (orderEntries.Length == 1)
                foodImage1.rectTransform.anchoredPosition = Vector2.zero;
            foodImage1.enabled = true;
            foodImage2.enabled = orderEntries.Length > 1;
            behavior.SetMenuOrder(nextOrderNumber++, orderEntries);
            SetupBubbleClick(customerId, bubbleTransform, behavior);
        }

        bubbleTransform.gameObject.SetActive(true);
    }

    private void SetupBubbleClick(int customerId, Transform bubbleTransform, CustomerBehavior behavior)
    {
        GameObject customerObject = spawnedCustomers[customerId];
        foreach (Graphic graphic in customerObject.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
        foreach (Graphic graphic in bubbleTransform.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = true;

        Button button = bubbleTransform.GetComponent<Button>();
        if (button == null)
            button = bubbleTransform.gameObject.AddComponent<Button>();

        button.transition = Selectable.Transition.None;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => TakeOrder(customerId, bubbleTransform, behavior));
    }

    private void TakeOrder(int customerId, Transform bubbleTransform, CustomerBehavior behavior)
    {
        if (behavior.OrderAccepted || orderQueue.Count == 0 ||
            orderQueue[0] != customerId || behavior.State != CustomerState.WaitingToOrder)
            return;

        if (ticketRail == null)
        {
            Debug.LogError("Customers: Ticket Rail is not assigned.", this);
            return;
        }

        if (!ticketRail.AddTicket(customerId, behavior))
            return;

        if (!behavior.TryAcceptOrder())
        {
            if (ticketRail != null)
                ticketRail.RemoveTicket(customerId);
            Debug.LogError("The front customer could not enter the pickup queue after their ticket was created.", this);
            return;
        }

        bubbleTransform.gameObject.SetActive(false);
        orderQueue.RemoveAt(0);
        pickupQueue.Add(customerId);
    }

    private static void HideCustomerBubble(GameObject customerObject)
    {
        Transform bubbleTransform = customerObject.transform.Find("ChatBubble");
        if (bubbleTransform != null && bubbleTransform.gameObject.activeSelf)
            bubbleTransform.gameObject.SetActive(false);
    }

    public void customerLeave(int customerId)
    {
        if (!spawnedCustomers.TryGetValue(customerId, out GameObject customerObject))
            return;

        if (ticketRail != null)
            ticketRail.RemoveTicket(customerId);
        orderQueue.Remove(customerId);
        pickupQueue.Remove(customerId);
        leavingCustomers.Remove(customerId);
        spawnedCustomers.Remove(customerId);
        Destroy(customerObject);
    }

    public bool TryServeOrder(int customerId, bool matched)
    {
        if (!TryGetCustomer(customerId, out _, out CustomerBehavior behavior))
            return false;

        if (!behavior.OrderAccepted || behavior.State == CustomerState.Leaving)
            return false;

        behavior.RecordServedOrder(matched);
        if (!matched)
        {
            behavior.BecomeAngry();
            PlayOrderSound(mismatchSound);
        }

        int stars = 0;
        if (GameManager.Instance == null)
            Debug.LogError("Cannot record the served order because GameManager is unavailable.", this);
        else
        {
            stars = GameManager.Instance.RecordOrderServed(behavior.orderEntries, matched, behavior.mood);
            if (matched && !GameManager.Instance.IsDayEnding)
                PlayOrderSound(paymentSound);
        }

        behavior.ShowRatingStars(stars);
        behavior.StartLeaving();
        OrderServed?.Invoke(customerId, matched);
        return true;
    }

    private void PlayOrderSound(AudioClip clip)
    {
        if (clip != null && orderAudioSource != null)
            orderAudioSource.PlayOneShot(clip);
    }

    public string GetFoodName(int i)
    {
        if (foodNames != null && i >= 0 && i < foodNames.Length && !string.IsNullOrEmpty(foodNames[i]))
            return foodNames[i];
        return foodSprites[i].name;
    }

    public float GetFoodPrice(int i)
    {
        if (foodPrices != null && i >= 0 && i < foodPrices.Length)
            return foodPrices[i];
        return 5f;
    }

    private static Sprite GetIcon(MenuEntry entry)
    {
        return entry.ticketIcon != null ? entry.ticketIcon : entry.listIcon;
    }
}
