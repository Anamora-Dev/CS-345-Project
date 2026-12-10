
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PhoneController : MonoBehaviour
{
    public GameObject homeScreen;
    public GameObject[] appScreens;
    [SerializeField] private Sprite shortcutsIcon;

    [Header("End of Day Only Apps")]
    [SerializeField] private Button[] endOfDayOnlyButtons;

    [SerializeField] private Color disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    private Color[] originalColors;

    void Awake()
    {
        if (homeScreen == null)
        {
            Debug.LogError("PhoneController needs a home screen.", this);
            return;
        }

        if (shortcutsIcon == null)
        {
            Debug.LogError("PhoneController needs a shortcuts app icon.", this);
            return;
        }

        Transform screenParent = homeScreen.transform.parent;
        if (screenParent == null)
        {
            Debug.LogError("Phone home screen needs a parent for its app screens.", this);
            return;
        }

        TMP_Text sampleText = GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = sampleText != null ? sampleText.font : null;

        GameObject screenObject = new GameObject(
            "DeveloperShortcutsScreen",
            typeof(RectTransform),
            typeof(Image));

        screenObject.layer = homeScreen.layer;

        RectTransform screenRect = screenObject.GetComponent<RectTransform>();
        screenRect.SetParent(screenParent, false);
        screenRect.anchorMin = Vector2.zero;
        screenRect.anchorMax = Vector2.one;
        screenRect.offsetMin = Vector2.zero;
        screenRect.offsetMax = Vector2.zero;
        screenRect.localScale = new Vector3(0.8f, 0.7f, 1f);
        screenRect.SetSiblingIndex(appScreens != null ? appScreens.Length : 0);

        Image screenImage = screenObject.GetComponent<Image>();
        screenImage.color = new Color32(222, 232, 237, 255);
        screenImage.raycastTarget = true;

        screenObject.SetActive(false);

        DeveloperShortcutsApp shortcuts = screenObject.AddComponent<DeveloperShortcutsApp>();
        shortcuts.Initialize(this, font);

        CreateShortcutsIcon(screenObject);

        int screenCount = appScreens != null ? appScreens.Length : 0;
        Array.Resize(ref appScreens, screenCount + 1);
        appScreens[screenCount] = screenObject;

        // Save the original icon colors.
        originalColors = new Color[endOfDayOnlyButtons.Length];

        for (int i = 0; i < endOfDayOnlyButtons.Length; i++)
        {
            if (endOfDayOnlyButtons[i] != null &&
                endOfDayOnlyButtons[i].targetGraphic != null)
            {
                originalColors[i] = endOfDayOnlyButtons[i].targetGraphic.color;
            }
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RefreshAppAvailability();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshAppAvailability();
    }

    void RefreshAppAvailability()
    {
        bool canShop = GameManager.Instance != null &&
                       GameManager.Instance.CanShop;

        if (endOfDayOnlyButtons == null) return;

        for (int i = 0; i < endOfDayOnlyButtons.Length; i++)
        {
            Button button = endOfDayOnlyButtons[i];

            if (button == null) continue;

            button.interactable = canShop;

            if (button.targetGraphic != null)
            {
                button.targetGraphic.color = canShop
                    ? originalColors[i]
                    : disabledColor;
            }
        }
    }

    public void Open()
    {
        gameObject.SetActive(true);
        RefreshAppAvailability();
        ShowHome();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void ShowHome()
    {
        HideAllApps();
        homeScreen.SetActive(true);
    }

    public void OpenApp(GameObject screen)
    {
        homeScreen.SetActive(false);
        HideAllApps();
        screen.SetActive(true);
    }

    void HideAllApps()
    {
        foreach (var s in appScreens)
            s.SetActive(false);
    }

    void CreateShortcutsIcon(GameObject screen)
    {
        GameObject iconObject = new GameObject(
            "ShortcutsAppButton",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));

        iconObject.layer = homeScreen.layer;

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(homeScreen.transform, false);
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(26f, -5f);
        iconRect.sizeDelta = new Vector2(34f, 26f);
        iconRect.localScale = new Vector3(0.75f, 0.75f, 1f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = shortcutsIcon;
        icon.raycastTarget = true;

        Button button = iconObject.GetComponent<Button>();
        button.targetGraphic = icon;
        button.onClick.AddListener(() => OpenApp(screen));
    }
}
