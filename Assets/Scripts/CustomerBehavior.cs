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

    public CustomerOrder order;     // recipes + ticket number for this customer
    public bool ticketTaken;        // true once the player clicked the bubble
    public CustomerState State; // Public getter for the customer state
    public Image bodyImage;
    private RectTransform customerRectTransform; // Reference to the customer's RectTransform

    public CustomerState State => state;
    public bool OrderAccepted { get; private set; }
    public bool? ServedOrderMatched { get; private set; }
    public int orderNumber;
    public int[] orderItems;
    public Recipe[] orderRecipes;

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

    public void SetOrder(int number, int[] items)
    {
        orderNumber = number;
        orderItems = items;
    }

    public void SetRecipeOrder(int number, Recipe[] recipes)
    {
        orderNumber = number;
        orderRecipes = recipes;
    }

    private void Update()
    {
        if (state != CustomerState.WaitingToOrder && state != CustomerState.WaitingForPickup)
            return;

        moodChangeTimer += Time.deltaTime;

        if (moodChangeTimer >= 30f && mood == CustomerMood.Default)
            ChangeMood();
        else if (moodChangeTimer >= 60f && mood == CustomerMood.Annoyed)
            ChangeMood();
        else if (moodChangeTimer >= 90f && mood == CustomerMood.Angry)
            StartLeaving();
    }
}
