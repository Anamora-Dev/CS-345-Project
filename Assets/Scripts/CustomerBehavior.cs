using UnityEngine;
using UnityEngine.UI;

public enum CustomerState
{
    EnteringOrderQueue,
    WaitingToOrder,
    MovingToPickupQueue,
    WaitingForPickup,
    Leaving
}

public class CustomerBehavior : MonoBehaviour
{
    public CustomerAppearance appearance;
    public CustomerMood mood;
    public float moodChangeTimer;

    public CustomerOrder order;     // items + ticket number for this customer
    public bool ticketTaken;        // true once the player clicked the bubble
    public Image bodyImage;
    private CustomerState state;

    public CustomerState State => state;
    public bool OrderAccepted { get; private set; }
    public bool? ServedOrderMatched { get; private set; }
    public int orderNumber;
    public MenuEntry[] orderEntries;

    public void Initialize(CustomerAppearance customerAppearance)
    {
        appearance = customerAppearance;
        Transform body = transform.Find("Body");
        bodyImage = body != null ? body.GetComponent<Image>() : null;

        if (bodyImage == null)
            Debug.LogWarning("Body Image component not found on the customer GameObject.", this);
        else
            bodyImage.sprite = appearance.defaultSprite;

        mood = CustomerMood.Default;
        moodChangeTimer = 0f;
        OrderAccepted = false;
        ServedOrderMatched = null;
        state = CustomerState.EnteringOrderQueue;
    }

    public void ReachOrderQueuePosition()
    {
        if (state == CustomerState.EnteringOrderQueue)
            state = CustomerState.WaitingToOrder;
    }

    public bool TryAcceptOrder()
    {
        if (state != CustomerState.WaitingToOrder || OrderAccepted)
            return false;

        OrderAccepted = true;
        moodChangeTimer = 0f;
        state = CustomerState.MovingToPickupQueue;
        return true;
    }

    public void ReachPickupQueuePosition()
    {
        if (state == CustomerState.MovingToPickupQueue)
        {
            moodChangeTimer = 0f;
            state = CustomerState.WaitingForPickup;
        }
    }

    public void StartLeaving()
    {
        state = CustomerState.Leaving;
    }

    public void RecordServedOrder(bool matched)
    {
        ServedOrderMatched = matched;
    }

    public void ChangeMood()
    {
        if (bodyImage == null)
            return;

        switch (mood)
        {
            case CustomerMood.Default:
                mood = CustomerMood.Annoyed;
                bodyImage.sprite = appearance.annoyedSprite;
                break;
            case CustomerMood.Annoyed:
                mood = CustomerMood.Angry;
                bodyImage.sprite = appearance.angrySprite;
                break;
        }
    }

    public void BecomeAngry()
    {
        mood = CustomerMood.Angry;
        if (bodyImage != null && appearance != null)
            bodyImage.sprite = appearance.angrySprite;
    }

    public void SetMenuOrder(int number, MenuEntry[] entries)
    {
        orderNumber = number;
        orderEntries = entries;
    }

    private void Update()
    {
        if (state != CustomerState.WaitingToOrder && state != CustomerState.WaitingForPickup)
            return;

        moodChangeTimer += Time.deltaTime;

        int day = Mathf.Clamp(GameManager.Instance.CurrentDay, 1, 60);
        float annoyedAfter = day <= 20 ? 60f : day <= 40 ? 45f : 30f;
        float angryAfter = day <= 20 ? 120f : day <= 40 ? 90f : 60f;
        float leaveAfter = day <= 20 ? 180f : day <= 40 ? 120f : 90f;

        if (moodChangeTimer >= annoyedAfter && mood == CustomerMood.Default)
            ChangeMood();
        else if (moodChangeTimer >= angryAfter && mood == CustomerMood.Annoyed)
            ChangeMood();
        else if (moodChangeTimer >= leaveAfter && mood == CustomerMood.Angry)
            StartLeaving();
    }
}
