using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonScaleEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Pengaturan Scale")]
    [SerializeField] private float pressedScale = 0.9f; // Ukuran saat ditekan
    [SerializeField] private float speed = 15f;         // Kecepatan animasi

    private Vector3 originalScale;
    private Vector3 targetScale;

    void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    void Update()
    {
        // Mengubah ukuran secara halus menuju targetScale
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * speed);
    }

    // Terpanggil saat tombol mulai ditekan
    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = originalScale * pressedScale;
    }

    // Terpanggil saat klik dilepas
    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = originalScale;
    }
}