using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PhoneController : MonoBehaviour
{
    public GameObject homeScreen;
    public GameObject[] appScreens;
    [SerializeField] private Sprite shortcutsIcon;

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
    }

    public void Open()  { gameObject.SetActive(true); ShowHome(); }
    public void Close() { gameObject.SetActive(false); }

    public void ShowHome()
    {
        HideAllApps();
        homeScreen.SetActive(true);
    }

    // Wire each app icon's OnClick to this, and drag that app's screen into the slot
    public void OpenApp(GameObject screen)
    {
        homeScreen.SetActive(false);
        HideAllApps();
        screen.SetActive(true);
    }

    void HideAllApps()
    {
        foreach (var s in appScreens) s.SetActive(false);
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