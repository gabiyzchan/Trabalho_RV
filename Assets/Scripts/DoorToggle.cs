using UnityEngine;

/// <summary>
/// Alterna entre o modelo de porta fechada e porta aberta ao clicar em VR.
/// </summary>
public class DoorToggle : MonoBehaviour
{
    [Header("Modelos da Porta")]
    public GameObject closedDoor;
    public GameObject openDoor;

    [Header("Estado Atual")]
    public bool isOpen = false;

    private void Start()
    {
        ApplyState();
    }

    /// <summary>
    /// Abre se estiver fechada, ou fecha se estiver aberta.
    /// Conecte este método ao evento Select Entered do XR Simple Interactable.
    /// </summary>
    public void ToggleDoor()
    {
        isOpen = !isOpen;
        ApplyState();
    }

    public void SetOpen(bool open)
    {
        isOpen = open;
        ApplyState();
    }

    private void ApplyState()
    {
        if (closedDoor != null) closedDoor.SetActive(!isOpen);
        if (openDoor != null) openDoor.SetActive(isOpen);
    }
}
