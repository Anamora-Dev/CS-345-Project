using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;

public class DeveloperShortcutsApp : MonoBehaviour
{
    private PhoneController phone;
    private Button skipTimeButton;
    private Button stadiumButton;
    private Button beachButton;
    private TMP_FontAsset font;
    private bool shortcutInProgress;

    public void Initialize(PhoneController phoneController, TMP_FontAsset textFont)
    {
        phone = phoneController;
        font = textFont;

        CreateLabel(
            "ShortcutsTitle",
            "DEMO SHORTCUTS",
            new Vector2(0f, 32f),
            new Vector2(80f, 12f),
            8f,
            new Color32(35, 57, 70, 255));

        CreateLabel(
            "ShortcutsDescription",
            "Kitchen: skip one minute per click",
            new Vector2(0f, 22f),
            new Vector2(86f, 8f),
            5.5f,
            new Color32(35, 57, 70, 255));

        skipTimeButton = CreateShortcutButton(
            "Skip Time",
            "Skip Time\n-1 minute",
            new Vector2(0f, 10f),
            SkipOneMinute);
        stadiumButton = CreateShortcutButton(
            "Stadium",
            "Stadium\nDay 20 | $59,234",
            new Vector2(0f, -9f),
            JumpToStadium);
        beachButton = CreateShortcutButton(
            "Beach",
            "Beach\nDay 60 | $101,123",
            new Vector2(0f, -28f),
            JumpToBeach);

        CreateHomeButton();
        RefreshSkipTimeButton();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RefreshSkipTimeButton();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSkipTimeButton();
    }

    private void RefreshSkipTimeButton()
    {
        if (skipTimeButton != null)
            skipTimeButton.interactable =
                GameManager.Instance != null && GameManager.Instance.CanSkipDayTimer;
    }

    private void SkipOneMinute()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("Skip Time needs an active GameManager.", this);
            return;
        }

        GameManager.Instance.SkipDayTimerMinute();
        RefreshSkipTimeButton();
    }

    private void JumpToStadium()
    {
        BeginProgressShortcut("Stadium", 20, 59234f);
    }

    private void JumpToBeach()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("Beach shortcut needs an active GameManager.", this);
            return;
        }

        BeginProgressShortcut("Beach", 60, 101123f);
    }

    private void BeginProgressShortcut(string locationName, int day, float? earnings)
    {
        if (shortcutInProgress)
            return;

        if (GameManager.Instance == null)
        {
            Debug.LogError("Progress shortcuts need an active GameManager.", this);
            return;
        }

        if (LocationManager.Instance == null)
        {
            Debug.LogError("Progress shortcuts need an active LocationManager.", this);
            return;
        }

        LocationData location = FindLocation(locationName);
        if (location == null)
            return;

        shortcutInProgress = true;
        skipTimeButton.interactable = false;
        stadiumButton.interactable = false;
        beachButton.interactable = false;
        StartCoroutine(LoadDemoDay(location, day, earnings));
    }

    private IEnumerator LoadDemoDay(LocationData location, int day, float? earnings)
    {
        GameManager gameManager = GameManager.Instance;
        LocationManager locationManager = LocationManager.Instance;
        if (gameManager == null || locationManager == null)
        {
            Debug.LogError("Progress shortcuts lost a required game manager.", this);
            yield break;
        }

        gameManager.PrepareDeveloperDay(day, earnings);
        if (!locationManager.SetLocationForDeveloperShortcut(location))
            yield break;

        ScreenFader fader = FindAnyObjectByType<ScreenFader>();
        if (fader != null)
            yield return fader.FadeOut();

        SceneManager.LoadScene(GameManager.VanScene);
    }

    private LocationData FindLocation(string locationName)
    {
        LocationData[] locations = LocationManager.Instance.locations;
        if (locations != null)
        {
            foreach (LocationData location in locations)
            {
                if (location != null &&
                    string.Equals(location.displayName, locationName, StringComparison.OrdinalIgnoreCase))
                    return location;
            }
        }

        Debug.LogError("LocationManager is missing the " + locationName + " location.", this);
        return null;
    }

    private void CreateHomeButton()
    {
        GameObject homeButtonObject = new GameObject(
            "HomeButton",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));
        homeButtonObject.layer = gameObject.layer;

        RectTransform homeButtonRect = homeButtonObject.GetComponent<RectTransform>();
        homeButtonRect.SetParent(transform, false);
        homeButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        homeButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        homeButtonRect.anchoredPosition = new Vector2(-2f, -42.3f);
        homeButtonRect.sizeDelta = new Vector2(18.66666f, 12.34375f);

        Image background = homeButtonObject.GetComponent<Image>();
        background.color = new Color(1f, 1f, 1f, 0f);
        background.raycastTarget = true;

        Button button = homeButtonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(phone.ShowHome);
    }

    private Button CreateShortcutButton(
        string objectName,
        string label,
        Vector2 position,
        UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));
        buttonObject.layer = gameObject.layer;

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(transform, false);
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(84f, 16f);

        Image background = buttonObject.GetComponent<Image>();
        background.color = new Color32(46, 105, 151, 255);
        background.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        TMP_Text buttonText = CreateLabel(
            objectName + "Label",
            label,
            Vector2.zero,
            new Vector2(82f, 15f),
            8f,
            Color.white,
            buttonObject.transform);
        buttonText.raycastTarget = false;

        return button;
    }

    private TMP_Text CreateLabel(
        string objectName,
        string label,
        Vector2 position,
        Vector2 size,
        float fontSize,
        Color color,
        Transform parent = null)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = gameObject.layer;
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(parent != null ? parent : transform, false);

        if (parent == null)
        {
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = position;
            textRect.sizeDelta = size;
        }
        else
        {
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.text = label;
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = 5f;
        text.fontSizeMax = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.verticalAlignment = VerticalAlignmentOptions.Middle;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }
}
