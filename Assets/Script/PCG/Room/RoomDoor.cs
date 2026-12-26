
using UnityEngine;

public class RoomDoor : MonoBehaviour
{
    [Header("Door Object")]
    [SerializeField] private GameObject doorVisual;

    [Header("Initial State")]
    [SerializeField] private bool startOpen = true;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (startOpen)
            Open();
        else
            Lock();
    }

    public void Open()
    {
        IsOpen = true;

        if (doorVisual != null)
            doorVisual.SetActive(false);
    }

    public void Lock()
    {
        IsOpen = false;

        if (doorVisual != null)
            doorVisual.SetActive(true);
    }
}
