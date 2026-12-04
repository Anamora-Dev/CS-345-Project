using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

public class EventManager : MonoBehaviour
{
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip storyMusic;
    [SerializeField] private ScreenFader fader;
    [System.Serializable] public class StorySlide
    { 
        public Sprite image;

        [TextArea(3, 10)]
        public string dialogue;
    }

    public GameObject storyPanel;

    public Image storyImage;
    public TMP_Text storyText;
    public StorySlide[] storySlides;
    private int currentSlideIndex = 0;
    private bool leavingIntro = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Show the main menu on start up of the game
        mainMenu.SetActive(true);
        storyPanel.SetActive(false);
        currentSlideIndex = 0;
    }

    public void StartGame()
    {
        // Hide the main menu and start the game when you press Start
        mainMenu.SetActive(false);
        musicSource.clip = storyMusic;
        musicSource.Play();
        storyPanel.SetActive(true);
        ShowNextSlide();
    }

    public void ShowNextSlide()
    {
        if (currentSlideIndex < storySlides.Length)
        {
            // Display the current slide's image and dialogue
            storyImage.sprite = storySlides[currentSlideIndex].image;
            storyText.text = storySlides[currentSlideIndex].dialogue;
            TMP_Text congrats = storyImage.transform.Find("Congrats").GetComponent<TMP_Text>();
            TMP_Text letter = storyImage.transform.Find("Letter").GetComponent<TMP_Text>();
            TMP_Text tuition = storyImage.transform.Find("Tuition").GetComponent<TMP_Text>();
            
            if (currentSlideIndex == 6 || currentSlideIndex == 7 || currentSlideIndex == 8)
            {
                congrats.gameObject.SetActive(true);
                letter.gameObject.SetActive(true);
                tuition.gameObject.SetActive(true);
            } else
            {
                congrats.gameObject.SetActive(false);
                letter.gameObject.SetActive(false);
                tuition.gameObject.SetActive(false);
            }

            currentSlideIndex++;
        }
        else
        {
            // All slides have been shown, start the game?
            /*if (!leavingIntro)
            {
                StartCoroutine(GoToVanScene());
            }*/
            StartCoroutine(GoToVanScene());
        }
    }

    IEnumerator GoToVanScene()                                   
    {
        //leavingIntro = true;                 
        if (fader != null) yield return fader.FadeOut();
        SceneManager.LoadScene("VanServiceScene");
    }

    public void skipStory()
    {
        StartCoroutine(GoToVanScene());
    }

    public void QuitGame()
    {
        // Quit the application
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
