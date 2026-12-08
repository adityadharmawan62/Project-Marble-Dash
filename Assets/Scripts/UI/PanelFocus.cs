using UnityEngine;
using UnityEngine.EventSystems;

public class PanelFocus : MonoBehaviour
{
    [Header("Tombol pertama yang tersorot di dalam panel ini")]
    [SerializeField] private GameObject firstSelectedInPanel;

    private GameObject previousSelectedButton;

    private void OnEnable()
    {
        if (EventSystem.current == null) return;

        // 1. Simpan tombol terakhir yang diklik user (misal: tombol "Settings") sebelum panel ini aktif
        GameObject current = EventSystem.current.currentSelectedGameObject;
        if (current != null && current != firstSelectedInPanel)
        {
            previousSelectedButton = current;
        }

        // 2. Pindahkan sorotan gamepad ke tombol pertama di dalam panel baru
        if (firstSelectedInPanel != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelectedInPanel);
        }
    }

    private void OnDisable()
    {
        // Hindari error saat scene ditutup atau game berhenti
        if (EventSystem.current == null) return;

        // 3. Kembalikan sorotan gamepad ke tombol pembuka panel tadi saat panel ini ditutup
        if (previousSelectedButton != null && previousSelectedButton.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(previousSelectedButton);
        }
    }
}