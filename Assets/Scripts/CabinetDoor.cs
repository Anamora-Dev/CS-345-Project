using UnityEngine;
using UnityEngine.InputSystem;

public class CabinetDoor : MonoBehaviour, ICursorHoverTarget
{
    [SerializeField] private GameObject closedVisual;
    [SerializeField] private GameObject openVisual;

    [SerializeField] private Collider2D closedCollider;
    [SerializeField] private Collider2D openCollider;
    [SerializeField] AudioSource cabinetSound;

    private Camera cam;
    private bool isOpen;

    public bool IsOpen => isOpen;
    public bool JustOpened { get; private set; }
    public bool IsCursorInteractable
    {
        get
        {
            Collider2D activeCollider = isOpen ? openCollider : closedCollider;
            return activeCollider != null && activeCollider.enabled;
        }
    }

    void Awake()
    {
        cam = Camera.main;
        SetOpen(false);
    }

    void Update()
    {
        JustOpened = false;

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        Vector2 mouseWorld = cam.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        Collider2D activeCollider = isOpen ? openCollider : closedCollider;

        if (activeCollider != null && activeCollider.OverlapPoint(mouseWorld))
        {
            bool opening = !isOpen;
            SetOpen(opening);
            if (cabinetSound != null ) {
                cabinetSound.time = 0.3f;
                cabinetSound?.Play();
            }

            if (opening)
                JustOpened = true;
        }
    }

    void SetOpen(bool open)
    {
        isOpen = open;

        closedVisual.SetActive(!open);
        openVisual.SetActive(open);

        closedCollider.enabled = !open;
        openCollider.enabled = open;
    }
}