using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum ServiceState
{
    NewCustomer,
    ReturningFromKitchen
}

public struct Payout
{
    public int stars;       // 1 or 3
    public int tip;
    public int total;       // dish price (if correct) + tip
    public string reaction; // what the customer says
}

/// Survives scene changes and carries data between the van scene and the kitchen scene.
/// It creates itself automatically, so you don't need to place it in any scene.
public class GameManager : MonoBehaviour
{
    public const string VanScene = "VanServiceScene";
    public const string KitchenScene = "KitchenScene";
    public const string EndOfDayScene = "EndOfDayScene";
    private const float SalesTaxRate = 0.05f;

    public static GameManager Instance { get; private set; }

    [Header("Player")]
    public int Coins = 500;
    public float TipMultiplier = 1f; // later: better truck = higher multiplier

    [Header("Day")]
    [Range(1, 60)] public int CurrentDay = 1;
    public float timeTook { get; private set; }
    public float DailyTips { get; private set; }
    public float DailyEarnings { get; private set; }
    public float AllTimeTips { get; private set; }
    public float AllTimeEarnings { get; private set; }
    public int AllTimeRatingStars { get; private set; }
    public int CustomersServed { get; private set; }
    public float DailyRating => dailyRatingCount == 0 ? 0f : dailyStarTotal / (float)dailyRatingCount;
    public bool IsDayEnding => dayEnding;
    public bool CanSkipDayTimer =>
        dayTimerStarted && !dayEnding &&
        SceneManager.GetActiveScene().name == KitchenScene;

    [Header("Current order (read by the kitchen scene)")]
    public Order CurrentOrder;
    public float OrderStartTime;
    public ServiceState State = ServiceState.NewCustomer;

    [Header("Result (written by the kitchen scene)")]
    public bool FinishedCorrectDish;
    public float FinishedQuality; // 0..1
    public float FinishedTime;    // seconds

    public event System.Action OnCoinsChanged;
    public bool CanShop => SceneManager.GetActiveScene().name == EndOfDayScene;

    private TMP_Text dayTimerText;
    private TMP_Text customersServedText;
    private TMP_Text dailyEarningsText;
    private TMP_Text dailyTipsText;
    private float dayTimeRemaining;
    private float dayDurationSeconds;
    private bool dayTimerStarted;
    private bool dayEnding;
    private int dailyStarTotal;
    private int dailyRatingCount;
    private int lastDisplayedSecond = -1;
    private int lastSyncedDay = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>(); // Awake sets Instance + DontDestroyOnLoad
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        // Detect changes to CurrentDay, including Inspector slider changes.
        if (RecipeBook.Instance != null && lastSyncedDay != CurrentDay)
        {
            lastSyncedDay = CurrentDay;
            RecipeBook.Instance.SyncProgression();
        }

        // Existing timer logic.
        if (!dayTimerStarted || dayEnding)
            return;

        dayTimeRemaining = Mathf.Max(0f, dayTimeRemaining - Time.deltaTime);
        UpdateDayTimerText();

        if (dayTimeRemaining <= 0f)
            EndDay();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Keep recipe and location unlocks synchronized with the current day.
        if (RecipeBook.Instance != null)
            RecipeBook.Instance.SyncProgression();
        dayTimerText = null;
        customersServedText = null;
        dailyEarningsText = null;
        if (scene.name == KitchenScene)
        {
            GameObject timerObject = GameObject.Find("DayTimerText");
            if (timerObject == null)
            {
                Debug.LogError("KitchenScene needs an active DayTimerText object.", this);
            }
            else
            {
                dayTimerText = timerObject.GetComponent<TMP_Text>();
                if (dayTimerText == null)
                    Debug.LogError("DayTimerText needs a TextMeshPro text component.", timerObject);
            }

            customersServedText = FindKitchenHudText("CustomersServedText");
            dailyEarningsText = FindKitchenHudText("MoneyEarnedText");
            dailyTipsText = FindKitchenHudText("TipsText");

            if (!dayTimerStarted)
                StartDayTimer();

            UpdateDayTimerText();
            UpdateKitchenHud();
            return;
        }

        if (scene.name == EndOfDayScene)
            //ShowEndOfDaySummary();
            EODReport();
    }

    void EODReport()
    {
        //on start, shut tablet off
        EODTablet report = FindAnyObjectByType<EODTablet>();
        if (report != null)
        {
            report.updateReport(timeTook, CustomersServed, DailyRating, DailyTips, DailyEarnings, CurrentDay);
        } else
        {
            Debug.Log("Umm report is null?");
        }
    }
    void ShowEndOfDaySummary()
    {
        TMP_Text titleText = FindEndOfDayText("EndOfDayTitle");
        TMP_Text dayText = FindEndOfDayText("DayNumberText");
        TMP_Text earningsText = FindEndOfDayText("MoneyEarnedText");
        TMP_Text ratingText = FindEndOfDayText("Rating Text", "RatingText");
        TMP_Text customersText = FindEndOfDayText("CustomersServedText");

        if (titleText != null)
            titleText.text = CurrentDay >= 60 ? "GAME COMPLETE" : "END OF DAY";
        if (dayText != null)
            dayText.text = "Day " + CurrentDay;
        if (earningsText != null)
            earningsText.text = "Money Earned: $" +
                                DailyEarnings.ToString("0.00", CultureInfo.InvariantCulture);
        if (ratingText != null)
            ratingText.text = string.Format("Rating: {0:0.0} / 3", DailyRating);
        if (customersText != null)
            customersText.text = "Customers Served: " + CustomersServed;

        GameObject buttonObject = FindSceneObject("Continue Button", "ContinueButton");
        if (buttonObject == null)
        {
            Debug.LogError("EndOfDayScene needs a Continue Button.", this);
        }
        else
        {
            Button continueButton = buttonObject.GetComponent<Button>();
            if (continueButton == null)
            {
                Debug.LogError("Continue Button needs a Button component.", buttonObject);
            }
            else
            {
                continueButton.onClick.AddListener(ContinueToNextDay);
                TMP_Text buttonText = continueButton.GetComponentInChildren<TMP_Text>(true);
                if (CurrentDay >= 60)
                {
                    continueButton.interactable = false;
                    if (buttonText != null)
                        buttonText.text = "60 Days Complete";
                }
                else if (buttonText != null)
                {
                    buttonText.text = "Continue";
                }
            }
        }

        ScreenFader fader = FindAnyObjectByType<ScreenFader>();
        if (fader == null)
        {
            Debug.LogError("EndOfDayScene needs a ScreenFader.", this);
            return;
        }

        CanvasGroup fadeGroup = fader.GetComponent<CanvasGroup>();
        if (fadeGroup == null)
        {
            Debug.LogError("The EndOfDay ScreenFader needs a CanvasGroup.", fader);
            return;
        }

        fadeGroup.alpha = 1f;
        StartCoroutine(fader.FadeIn());
    }

    TMP_Text FindEndOfDayText(params string[] objectNames)
    {
        GameObject textObject = FindSceneObject(objectNames);
        if (textObject == null)
        {
            Debug.LogError("EndOfDayScene is missing text object '" + objectNames[0] + "'.", this);
            return null;
        }

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        if (text == null)
            Debug.LogError(textObject.name + " needs a TextMeshPro component.", textObject);

        return text;
    }

    TMP_Text FindKitchenHudText(string objectName)
    {
        GameObject textObject = GameObject.Find(objectName);
        if (textObject == null)
        {
            Debug.LogError("KitchenScene is missing active text object '" + objectName + "'.", this);
            return null;
        }

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        if (text == null)
            Debug.LogError(objectName + " needs a TextMeshPro component.", textObject);
        else
            text.raycastTarget = false;

        return text;
    }

    GameObject FindSceneObject(params string[] objectNames)
    {
        foreach (string objectName in objectNames)
        {
            GameObject sceneObject = GameObject.Find(objectName);
            if (sceneObject != null)
                return sceneObject;
        }

        return null;
    }

    System.Collections.IEnumerator EndDayTransition()
    {
        ScreenFader fader = FindAnyObjectByType<ScreenFader>();
        if (fader == null)
        {
            Debug.LogError("The current scene needs a ScreenFader to end the day.", this);
        }
        else
        {
            yield return fader.FadeOut();
        }

        SceneManager.LoadScene(EndOfDayScene);
    }


    public void StartDay()
    {
        if (dayEnding)
            return;

        if (!dayTimerStarted)
            StartDayTimer();
    }

    public void StartOrder(Order order)
    {
        if (dayEnding)
            return;

        StartDay();

        CurrentOrder = order;
        OrderStartTime = Time.time;
        State = ServiceState.NewCustomer;
    }

    public static int GetDayDurationMinutes(int day)
    {
        int boundedDay = Mathf.Clamp(day, 1, 60);
        return 5 + 2 * ((boundedDay - 1) / 10);
    }

    public void RecordDailyPayout(Payout payout)
    {
        if (dayEnding)
            return;

        float earnings = payout.total - payout.tip;
        DailyEarnings = Mathf.Round((DailyEarnings + earnings) * 100f) / 100f;
        DailyTips = Mathf.Round((DailyTips + payout.tip) * 100f) / 100f;
        AllTimeEarnings = Mathf.Round((AllTimeEarnings + earnings) * 100f) / 100f;
        AllTimeTips = Mathf.Round((AllTimeTips + payout.tip) * 100f) / 100f;
        CustomersServed++;
        dailyStarTotal += payout.stars;
        AllTimeRatingStars += payout.stars;
        dailyRatingCount++;
        UpdateKitchenHud();
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount < 0 || Coins < amount)
            return false;

        Coins -= amount;
        OnCoinsChanged?.Invoke();
        return true;
    }

    public int RecordOrderServed(
        IReadOnlyList<MenuEntry> items,
        bool orderMatched,
        CustomerMood customerMood)
    {
        if (dayEnding)
            return 0;

        int stars = !orderMatched ? 0 :
            customerMood == CustomerMood.Default ? 3 :
            customerMood == CustomerMood.Annoyed ? 2 : 1;
        dailyStarTotal += stars;
        AllTimeRatingStars += stars;
        dailyRatingCount++;

        if (orderMatched)
        {
            CustomersServed++;

            if (items == null || items.Count == 0)
            {
                Debug.LogError("Cannot record earnings for a served order without items.", this);
            }
            else
            {
                float orderSubtotal = 0f;
                foreach (MenuEntry entry in items)
                {
                    if (entry == null || entry.menuPrice < 0f)
                    {
                        Debug.LogError("Cannot record earnings for an order with an invalid menu price.", this);
                        orderSubtotal = 0f;
                        break;
                    }

                    orderSubtotal += entry.menuPrice;
                }

                float tax = Mathf.Round(orderSubtotal * SalesTaxRate * 100f) / 100f;
                float orderTotal = orderSubtotal + tax;
                DailyEarnings = Mathf.Round((DailyEarnings + orderTotal) * 100f) / 100f;
                AllTimeEarnings = Mathf.Round((AllTimeEarnings + orderTotal) * 100f) / 100f;

                int tipPercent = customerMood == CustomerMood.Default ? 25 :
                    customerMood == CustomerMood.Annoyed ? 10 : 0;
                int tip = Mathf.RoundToInt(orderSubtotal * tipPercent / 100f);
                DailyTips = Mathf.Round((DailyTips + tip) * 100f) / 100f;
                AllTimeTips = Mathf.Round((AllTimeTips + tip) * 100f) / 100f;
                Coins += Mathf.RoundToInt(orderTotal + tip);
                OnCoinsChanged?.Invoke();
            }
        }

        UpdateKitchenHud();
        return stars;
    }

    public void RecordUnservedOrderRating()
    {
        if (dayEnding)
            return;

        dailyRatingCount++;
    }

    void UpdateKitchenHud()
    {
        if (customersServedText != null)
            customersServedText.text = "Served: " + CustomersServed;
        if (dailyEarningsText != null)
            dailyEarningsText.text = "Earnings: $" +
                                     DailyEarnings.ToString("0.00", CultureInfo.InvariantCulture);
        if (dailyTipsText != null)
            dailyTipsText.text = "Tips: $" +
                                 DailyTips.ToString("0.00", CultureInfo.InvariantCulture);
    }

    void StartDayTimer()
    {
        CurrentDay = Mathf.Clamp(CurrentDay, 1, 60);
        dayDurationSeconds = GetDayDurationMinutes(CurrentDay) * 60f;
        dayTimeRemaining = dayDurationSeconds;
        dayTimerStarted = true;
        lastDisplayedSecond = -1;
        UpdateDayTimerText();
    }

    public void SkipDayTimerMinute()
    {
        if (!CanSkipDayTimer)
            return;

        dayTimeRemaining = Mathf.Max(0f, dayTimeRemaining - 60f);
        UpdateDayTimerText();

        if (dayTimeRemaining <= 0f)
            EndDay();
    }

    void EndDay()
    {
        if (dayEnding)
            return;

        dayEnding = true;
        timeCompleted();
        StartCoroutine(EndDayTransition());
    }

    public void PrepareDeveloperDay(int day, float? totalEarnings)
    {
        if (day < 1 || day > 60 ||
            (totalEarnings.HasValue &&
             (totalEarnings.Value < 0f ||
              float.IsNaN(totalEarnings.Value) ||
              float.IsInfinity(totalEarnings.Value))))
        {
            Debug.LogError("Developer shortcut received invalid day or earnings.", this);
            return;
        }

        CurrentDay = day;
        if (totalEarnings.HasValue)
        {
            AllTimeEarnings = totalEarnings.Value;
            AllTimeTips = 0f;
            AllTimeRatingStars = 0;
        }
        bool coinsChanged = Coins != 0;
        Coins = 0;
        DailyEarnings = 0f;
        DailyTips = 0f;
        CustomersServed = 0;
        dailyStarTotal = 0;
        dailyRatingCount = 0;
        timeTook = 0f;
        dayTimerStarted = false;
        dayDurationSeconds = 0f;
        dayTimeRemaining = 0f;
        dayEnding = false;
        lastDisplayedSecond = -1;
        CurrentOrder = null;
        State = ServiceState.NewCustomer;
        FinishedCorrectDish = false;
        FinishedQuality = 0f;
        FinishedTime = 0f;

        if (RecipeBook.Instance == null)
            Debug.LogError("Developer shortcuts need an active RecipeBook.", this);
        else
            RecipeBook.Instance.UnlockMilestonesForDay(CurrentDay);

        UpdateKitchenHud();
        if (coinsChanged)
            OnCoinsChanged?.Invoke();
    }

    void UpdateDayTimerText()
    {
        if (dayTimerText == null)
            return;

        int totalSeconds = Mathf.CeilToInt(dayTimeRemaining);
        if (totalSeconds == lastDisplayedSecond)
            return;

        lastDisplayedSecond = totalSeconds;
        dayTimerText.text = string.Format("{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
    }

    void timeCompleted()
    {
        timeTook = Mathf.Round((dayDurationSeconds - dayTimeRemaining) * 100f) / 100f;
    }

    public void ContinueToNextDay()
    {
        
        if (CurrentDay >= 60)
            return;

        CurrentDay++;
        if (RecipeBook.Instance != null)
            RecipeBook.Instance.UnlockMilestonesForDay(CurrentDay);
        DailyEarnings = 0f;
        DailyTips = 0f;
        CustomersServed = 0;
        dailyStarTotal = 0;
        dailyRatingCount = 0;
        dayTimerStarted = false;
        dayDurationSeconds = 0f;
        dayEnding = false;
        dayTimeRemaining = 0f;
        lastDisplayedSecond = -1;
        CurrentOrder = null;
        State = ServiceState.NewCustomer;
        FinishedCorrectDish = false;
        FinishedQuality = 0f;
        FinishedTime = 0f;
        SceneManager.LoadScene(VanScene);
    }

    public void ResetForNextCustomer()
    {
        CurrentOrder = null;
        State = ServiceState.NewCustomer;
    }

    public void FinishOrder(string dishMade, float quality01 = 1f)
    {
        if (dayEnding)
            return;

        FinishedTime = Time.time - OrderStartTime;
        FinishedCorrectDish = CurrentOrder != null && dishMade == CurrentOrder.dishName;
        FinishedQuality = Mathf.Clamp01(quality01);
        State = ServiceState.ReturningFromKitchen;
        SceneManager.LoadScene(VanScene);
    }


    public Payout CalculatePayout()
    {
        // How long the customer is willing to wait (set per dish in Order.cs).
        float par = (CurrentOrder != null) ? CurrentOrder.parTimeSeconds : 30f;

        bool satisfied = FinishedCorrectDish;       // right dish?
        bool onTime    = FinishedTime <= par;       // fast enough?

        // Automatic rating: 3 stars if satisfied AND on time, otherwise 1 star.
        int stars = (satisfied && onTime) ? 3 : 1;

        int tip = Mathf.RoundToInt(stars * 2f * TipMultiplier);   // 3 stars = 6 tip, 1 star = 2 tip
        int basePay = satisfied && CurrentOrder != null ? CurrentOrder.price : 0;

        string reaction;
        if (!satisfied)   reaction = "Um... this isn't what I ordered.";
        else if (!onTime) reaction = "Thanks... but that took forever.";
        else              reaction = "Great, thank you!";

        return new Payout { stars = stars, tip = tip, total = basePay + tip, reaction = reaction };
    }
}