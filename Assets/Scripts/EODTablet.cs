using System;
using System.Collections;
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

    private IEnumerator Wait()
    {
        yield return new WaitForSecondsRealtime(1f);
        TabletOn.SetActive(true);
        yield return new WaitForSecondsRealtime(1f);
    }
}
