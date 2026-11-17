using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Target Follow")]
    public Transform target; // Masukkan objek Bola Player ke sini

    [Header("Pengaturan Jarak & Mouse")]
    public float distance = 5f; // Jarak kamera dari bola
    public float sensitivity = 2f; // Kecepatan putar mouse
    
    [Header("Batas Putaran Kamera (Y)")]
    public float minYAngle = -20f;
    public float maxYAngle = 80f;

    private float currentX = 0f;
    private float currentY = 20f; // Sudut awal agar sedikit menghadap ke bawah

    private MarbleController playerController;

    private void Start()
    {
        // Menyembunyikan dan mengunci kursor mouse di tengah layar
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Mengambil referensi MarbleController dari target
        if (target != null)
        {
            playerController = target.GetComponent<MarbleController>();
        }
    }

    private void LateUpdate()
    {
        if (target == null || playerController == null) return;

        // Membaca input rotasi kamera yang ditangkap oleh MarbleController (OnLook)
        Vector2 mouseDelta = playerController.lookInput;

        currentX += mouseDelta.x * sensitivity * 0.1f;
        currentY -= mouseDelta.y * sensitivity * 0.1f;

        // Batasi kamera agar tidak terbalik saat melihat ke atas/bawah
        currentY = Mathf.Clamp(currentY, minYAngle, maxYAngle);

        // Hitung posisi dan rotasi baru
        Vector3 dir = new Vector3(0, 0, -distance);
        Quaternion rotation = Quaternion.Euler(currentY, currentX, 0);

        // Terapkan ke kamera
        transform.position = target.position + rotation * dir;
        transform.LookAt(target.position);
    }
}