using System.Collections;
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
    [Header("Voice audio")]
    [SerializeField] private AudioClip defaultVoice;
    [SerializeField] private AudioClip annoyedVoice;
    [SerializeField] private AudioClip angryVoice;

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
    private RectTransform ratingStarsRow;

    private static Sprite cachedRatingStarSprite;
    private static bool attemptedToLoadRatingStarSprite;
    private AudioSource voiceSource;

    private void Awake()
    {
        voiceSource = GetComponent<AudioSource>();
        if (voiceSource == null)
            voiceSource = gameObject.AddComponent<AudioSource>();

        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f;
    }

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
        PlayVoice(defaultVoice);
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
        if (state == CustomerState.Leaving)
            return;

        if (OrderAccepted && !ServedOrderMatched.HasValue)
        {
            if (GameManager.Instance == null)
                Debug.LogError("Cannot record an unserved order rating because GameManager is unavailable.", this);
            else
                GameManager.Instance.RecordUnservedOrderRating();
        }

        state = CustomerState.Leaving;
    }

    public void ShowRatingStars(int stars)
    {
        if (stars <= 0)
            return;

        if (stars > 3)
        {
            Debug.LogError("Customer rating must be between zero and three stars.", this);
            return;
        }

        if (bodyImage == null)
        {
            Debug.LogError("Cannot show customer rating stars because the Body Image is missing.", this);
            return;
        }

        Sprite starSprite = GetRatingStarSprite();
        if (starSprite == null)
            return;

        if (ratingStarsRow != null)
            Destroy(ratingStarsRow.gameObject);

        const float starSize = 24f;
        const float starSpacing = 3f;
        float rowWidth = stars * starSize + (stars - 1) * starSpacing;
        GameObject rowObject = new GameObject("RatingStars", typeof(RectTransform));
        ratingStarsRow = rowObject.GetComponent<RectTransform>();
        ratingStarsRow.SetParent(bodyImage.rectTransform, false);
        ratingStarsRow.anchorMin = new Vector2(0.5f, 1f);
        ratingStarsRow.anchorMax = new Vector2(0.5f, 1f);
        ratingStarsRow.pivot = new Vector2(0.5f, 0f);
        ratingStarsRow.anchoredPosition = new Vector2(0f, -4f);
        ratingStarsRow.sizeDelta = new Vector2(rowWidth, starSize);

        for (int i = 0; i < stars; i++)
        {
            GameObject starObject = new GameObject(
                "RatingStar" + (i + 1),
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            RectTransform starRect = starObject.GetComponent<RectTransform>();
            starRect.SetParent(ratingStarsRow, false);
            starRect.anchorMin = new Vector2(0.5f, 0.5f);
            starRect.anchorMax = new Vector2(0.5f, 0.5f);
            starRect.pivot = new Vector2(0.5f, 0.5f);
            starRect.sizeDelta = new Vector2(starSize, starSize);
            starRect.anchoredPosition = new Vector2(
                -rowWidth * 0.5f + starSize * 0.5f + i * (starSize + starSpacing),
                0f);

            Image starImage = starObject.GetComponent<Image>();
            starImage.sprite = starSprite;
            starImage.preserveAspect = true;
            starImage.raycastTarget = false;
        }

        ratingStarsRow.SetAsLastSibling();
        ratingStarsRow.localScale = Vector3.zero;
        StartCoroutine(PopRatingStars(ratingStarsRow));
    }

    private static Sprite GetRatingStarSprite()
    {
        if (cachedRatingStarSprite != null)
            return cachedRatingStarSprite;
        if (attemptedToLoadRatingStarSprite)
            return null;

        attemptedToLoadRatingStarSprite = true;
        Sprite[] sprites = Resources.LoadAll<Sprite>("star_pixel_transparent");
        if (sprites.Length == 0 || sprites[0] == null)
        {
            Debug.LogError("Could not load Assets/Resources/star_pixel_transparent.png for customer ratings.");
            return null;
        }

        cachedRatingStarSprite = sprites[0];
        return cachedRatingStarSprite;
    }

    private IEnumerator PopRatingStars(RectTransform row)
    {
        const float popDuration = 0.12f;
        const float settleDuration = 0.08f;
        const float overshoot = 1.15f;
        float elapsed = 0f;

        while (row != null && elapsed < popDuration)
        {
            row.localScale = Vector3.one * Mathf.Lerp(0f, overshoot, elapsed / popDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        elapsed = 0f;
        while (row != null && elapsed < settleDuration)
        {
            row.localScale = Vector3.one * Mathf.Lerp(overshoot, 1f, elapsed / settleDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (row != null)
            row.localScale = Vector3.one;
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
                PlayVoice(annoyedVoice);
                break;
            case CustomerMood.Annoyed:
                mood = CustomerMood.Angry;
                bodyImage.sprite = appearance.angrySprite;
                PlayVoice(angryVoice);
                break;
        }
    }

    public void BecomeAngry()
    {
        mood = CustomerMood.Angry;
        if (bodyImage != null && appearance != null)
            bodyImage.sprite = appearance.angrySprite;
    }

    private void PlayVoice(AudioClip clip)
    {
        if (clip != null && voiceSource != null)
            voiceSource.PlayOneShot(clip);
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
