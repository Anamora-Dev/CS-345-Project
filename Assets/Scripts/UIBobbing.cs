using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class UIBobbing : MonoBehaviour
{
    [SerializeField, Min(0f)] private float amplitude = 8f;
    [SerializeField, Min(0.01f)] private float cyclesPerSecond = 0.8f;

    private RectTransform rectTransform;
    private Vector2 restingPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        restingPosition = rectTransform.anchoredPosition;
    }

    private void Update()
    {
        Vector2 position = restingPosition;
        position.y += Mathf.Sin(Time.unscaledTime * cyclesPerSecond * Mathf.PI * 2f) * amplitude;
        rectTransform.anchoredPosition = position;
    }
}
