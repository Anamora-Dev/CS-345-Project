using System;
using System.Collections;
using System.Globalization;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class EODTablet : MonoBehaviour
{
    [SerializeField] Image TabletOff;
    [SerializeField] GameObject TabletOn;
    [SerializeField] GameObject TabletIntro;
    [SerializeField] RectTransform Tablet;

    [Header("Home Screen")]
    [SerializeField] GameObject homeScreen;
    [SerializeField] GameObject mapScreen;
    [SerializeField] GameObject restockScreen;
    [SerializeField] GameObject upgradeScreen;
    [SerializeField] GameObject restockOptions;
    [SerializeField] TMP_Dropdown dropdown;

    //[Header("Phone")]
    //[SerializeField] PhoneController phone;
    //[SerializeField] GameObject webstaurantScreen;
    //[SerializeField] float phoneOpenDelay = 3f;
    private AudioSource source;
    public AudioClip powerOn, celebrate;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TabletOff.gameObject.SetActive(true);
        TabletOn.SetActive(false);
        TabletIntro.SetActive(false);
        source = GetComponent<AudioSource>();
        Tablet.anchoredPosition = new Vector2(52f, -1000f);
        StartCoroutine(StartShow());
    }


    /*IEnumerator PopOpenPhone()
    {
        if (phone == null || webstaurantScreen == null)
        {
            Debug.LogError("Phone or Webstaurant Screen is not assigned.");
            yield break;
        }

        Vector3 targetScale = phone.transform.localScale;

        phone.Open();
        phone.OpenApp(webstaurantScreen);

        phone.transform.localScale = targetScale * 0.75f;

        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);

            phone.transform.localScale =
                Vector3.Lerp(targetScale * 0.75f, targetScale, progress);

            yield return null;
        }

        phone.transform.localScale = targetScale;
    }*/


    // Update is called once per frame
    void Update()
    {
        
    }

    IEnumerator StartShow()
    {
        yield return StartCoroutine(SlideTablet(new Vector2(52f, -72f), 0.75f));

        source.PlayOneShot(powerOn);
        yield return StartCoroutine(IntroFade()); //tablet fades on

        //Tablet intro starts small and gets bigger like a pop
        TabletIntro.transform.localScale = new Vector3(0.04943876f, 0.04943876f, 0.04943876f);
        TabletIntro.SetActive(true);

        yield return StartCoroutine(SmallToBig(new Vector3(0.59929f, 0.59929f, 0.59929f), 1f));

        yield return new WaitForSecondsRealtime(1f);
        TabletIntro.SetActive(false);
        TabletOn.SetActive(true);

        // Give the player time to see the report.
        //yield return new WaitForSecondsRealtime(phoneOpenDelay);

        // Open the phone with Webstaurant.
        //StartCoroutine(PopOpenPhone());
    }

    private IEnumerator IntroFade()
    {
        TabletOff.CrossFadeAlpha(0f, 1f, true);
        yield return new WaitForSecondsRealtime(1f);
        TabletOff.gameObject.SetActive(false);
    }

    private IEnumerator SlideTablet(Vector2 targetPosition, float duration)
    {
        Vector2 startPosition = Tablet.anchoredPosition;
        float time = 0f;

        while (time < duration)
        {
            Tablet.anchoredPosition = Vector2.Lerp(startPosition, targetPosition, Mathf.SmoothStep(0f, 1f, time / duration));
            time += Time.deltaTime;
            yield return null;
        }

        Tablet.anchoredPosition = targetPosition;
    }

    private IEnumerator SmallToBig(Vector3 targetScale, float duration)
    {
        source.clip = celebrate;
        source.Play();
        source.SetScheduledEndTime(AudioSettings.dspTime + 3f);
        
        float time = 0f;
        Vector3 startScale = TabletIntro.transform.localScale;

        while (time < duration)
        {
            TabletIntro.transform.localScale = Vector3.Lerp(startScale, targetScale, time/duration);
            time += Time.deltaTime;
            yield return null;
        }

        TabletIntro.transform.localScale = targetScale;
    }
    
    private IEnumerator nextDay()
    {
        source.PlayOneShot(powerOn);
        TabletOff.gameObject.SetActive(true);
        TabletOff.CrossFadeAlpha(1f, 1f, true); 

        yield return new WaitForSecondsRealtime(1f);

        TabletOn.SetActive(false);

        yield return StartCoroutine(SlideTablet(new Vector2(52f, -1000f), 0.75f));

        GameManager gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager != null)
        {
            gameManager.ContinueToNextDay();
        }
    }

    public void openMapScreen()
    {
        homeScreen.SetActive(false);
        mapScreen.SetActive(true);
    }

    public void openRestockScreen()
    {
        homeScreen.SetActive(false);
        restockScreen.SetActive(true);
    }

    public void openUpgradeScreen()
    {
        homeScreen.SetActive(false);
        upgradeScreen.SetActive(true);
    }

    public void returnToHomeScreen()
    {
        homeScreen.SetActive(true);
        mapScreen.SetActive(false);
        restockScreen.SetActive(false);
        upgradeScreen.SetActive(false);
    }

    public void goBackToRestockScreen()
    {
        homeScreen.SetActive(false);
        mapScreen.SetActive(false);
        restockScreen.SetActive(true);
        upgradeScreen.SetActive(false);
    }

    public void nextDayButton()
    {
        StartCoroutine(nextDay());
    }
    public void testReport(){
        Debug.Log("Testing report update");
        updateReport(120f, 50, 2.4f, 25.5f, 100.75f, 5);
        Debug.Log("Report updated");
    }

    public void changeRestockOptions(int value)
    {
        string food = dropdown.options[value].text;
        switch (food)
        {
            case "Fruit":
                deactivateRestockOptions();
                restockOptions.transform.Find("Fruit").gameObject.SetActive(true);
                break;
            case "Veggies":
                deactivateRestockOptions();
                restockOptions.transform.Find("Veggies").gameObject.SetActive(true);
                break;
            case "Protein":
                deactivateRestockOptions();
                restockOptions.transform.Find("Protein").gameObject.SetActive(true);
                break;
            case "Dairy":
                deactivateRestockOptions();
                restockOptions.transform.Find("Dairy").gameObject.SetActive(true);
                break;
            case "Bread":
                deactivateRestockOptions();
                restockOptions.transform.Find("Bread").gameObject.SetActive(true);
                break;
        }
    }

    private void deactivateRestockOptions()
    {
        foreach (Transform child in restockOptions.transform)
        {
            child.gameObject.SetActive(false);
        }
    }

    public void updateReport(float theTime, int customers, float rating, float tips, float earnings, int day)
    {
        TMP_Text timeTook = TabletOn.transform.Find("Time").GetComponent<TMP_Text>();
        TMP_Text customersServed = TabletOn.transform.Find("Customers").GetComponent<TMP_Text>();
        TMP_Text dailyRating = TabletOn.transform.Find("Rating").GetComponent<TMP_Text>();
        TMP_Text dailyTips = TabletOn.transform.Find("Tips").GetComponent<TMP_Text>();
        TMP_Text dailyEarnings = TabletOn.transform.Find("Total").GetComponent<TMP_Text>();
        TMP_Text complete = TabletIntro.transform.Find("DayTxt").GetComponent<TMP_Text>();

        timeTook.text = "Time Completed: " + string.Format("{0:00}:{1:00}", Mathf.FloorToInt(theTime / 60), Mathf.FloorToInt(theTime % 60));
        customersServed.text = "Customers Served: " + customers;
        dailyRating.text = "Average Rating: " + rating.ToString("0.0", CultureInfo.InvariantCulture) + " stars";
        dailyTips.text = "Tips Received: $" + tips.ToString("0.00", CultureInfo.InvariantCulture);
        dailyEarnings.text = "Money Earned: $" + earnings;
        complete.text = "Day " + day + " Complete!";
    }
}
