
using UnityEngine;

public class BackgroundSwitcher : MonoBehaviour
{
    GameObject current;

    void Start()
    {
        if (LocationManager.Instance == null)
        {
            Debug.LogError("BackgroundSwitcher cannot find LocationManager.");
            return;
        }

        LocationManager.Instance.OnLocationChanged += Apply;

        if (LocationManager.Instance.Current != null)
            Apply(LocationManager.Instance.Current);
    }

    void OnDestroy()
    {
        if (LocationManager.Instance != null)
            LocationManager.Instance.OnLocationChanged -= Apply;
    }

    void Apply(LocationData loc)
    {
        if (loc == null || loc.backgroundPrefab == null)
        {
            Debug.LogWarning("Location is missing its background prefab.");
            return;
        }

        if (current != null)
            Destroy(current);

        current = Instantiate(loc.backgroundPrefab, transform);
        current.transform.localPosition = Vector3.zero;
    }
}
