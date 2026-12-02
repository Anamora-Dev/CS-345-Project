using System;
using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class EODTablet : MonoBehaviour
{
    [SerializeField] Image TabletOff;
    [SerializeField] GameObject TabletOn;
    [SerializeField] GameObject TabletIntro;
    private AudioSource source;
    public AudioClip powerOn, celebrate;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TabletOff.gameObject.SetActive(true);
        TabletOn.SetActive(false);
        TabletIntro.SetActive(false);
        source = GetComponent<AudioSource>();
        StartCoroutine(StartShow());
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    IEnumerator StartShow()
    {
        source.PlayOneShot(powerOn);
        yield return StartCoroutine(IntroFade()); //tablet fades on

        //Tablet intro starts small and gets bigger like a pop
        TabletIntro.transform.localScale = new Vector3(0.04943876f, 0.04943876f, 0.04943876f);
        TabletIntro.SetActive(true);

        yield return StartCoroutine(SmallToBig(new Vector3(0.59929f, 0.59929f, 0.59929f), 1.5f));

        yield return new WaitForSecondsRealtime(1f);
        TabletIntro.SetActive(false);
        TabletOn.SetActive(true);
    }

    private IEnumerator IntroFade()
    {
        TabletOff.CrossFadeAlpha(0f, 1.5f, true);
        yield return new WaitForSecondsRealtime(1.5f);
        TabletOff.gameObject.SetActive(false);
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
    public void testReport(){
        updateReport(120f, 50, 4, 25.5f, 100.75f);
    }

    public void updateReport(float theTime, int customers, int rating, float tips, float earnings)
    {
        TMP_Text timeTook = TabletOn.transform.Find("Time").GetComponent<TMP_Text>();
        TMP_Text customersServed = TabletOn.transform.Find("Customers").GetComponent<TMP_Text>();
        TMP_Text dailyRating = TabletOn.transform.Find("Rating").GetComponent<TMP_Text>();
        TMP_Text dailyTips = TabletOn.transform.Find("Tips").GetComponent<TMP_Text>();
        TMP_Text dailyEarnings = TabletOn.transform.Find("Total").GetComponent<TMP_Text>();

        timeTook.text = "Time Completed: " + theTime;
        Debug.Log("Time: "+ theTime);
        customersServed.text = "Customers Served: " + customers;
        Debug.Log("Customers Served: " + customers);
        dailyRating.text = "Average Rating: " + rating +" stars";
        Debug.Log("Average Rating: " + rating);
        dailyTips.text = "Tips Received: $" + tips;
        Debug.Log("Tips Received: " + tips);
        dailyEarnings.text = "Money Earned: $" + earnings;
        Debug.Log("Money Earned: " + earnings);
    }
}
