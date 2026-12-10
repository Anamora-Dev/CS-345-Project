
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LocationButton : MonoBehaviour
{
    public LocationData location;
    public TMP_Text label;
    public Image icon;
    public TMP_Text statusText;

    Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    void OnEnable()
    {
        if (LocationManager.Instance != null)
        {
            LocationManager.Instance.OnLocationsChanged += Refresh;
            LocationManager.Instance.OnLocationChanged += Refresh;
        }

        Refresh();
    }

    void OnDisable()
    {
        if (LocationManager.Instance != null)
        {
            LocationManager.Instance.OnLocationsChanged -= Refresh;
            LocationManager.Instance.OnLocationChanged -= Refresh;
        }
    }

    void Start()
    {
        Refresh();
    }

    void Refresh(LocationData unused)
    {
        Refresh();
    }

    void Refresh()
    {
        if (location == null || LocationManager.Instance == null)
            return;

        bool unlocked = LocationManager.Instance.IsUnlocked(location);
        Debug.Log(
            location.displayName + 
            " | Unlocked: " + unlocked +
            " | Current Day: " + GameManager.Instance.CurrentDay
        );
        bool current = LocationManager.Instance.Current == location;

        button.interactable = unlocked;

        if (label != null)
            label.text = location.displayName;

        if (icon != null && location.mapIcon != null)
            icon.sprite = location.mapIcon;

        if (statusText != null)
        {
            statusText.text = !unlocked ? "LOCKED" :
                              current ? "CURRENT" : "";
        }
    }

    void OnClick()
    {
        if (LocationManager.Instance == null ||
            !LocationManager.Instance.SetLocation(location))
            return;

        GetComponentInParent<PhoneController>().Close();
    }
}
