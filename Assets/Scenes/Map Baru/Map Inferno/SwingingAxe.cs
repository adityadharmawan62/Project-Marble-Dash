using UnityEngine;
using UnityEngine.SceneManagement; // Digunakan untuk me-restart level/scene saat player mati

public class SwingingAxe : MonoBehaviour
{
    [Header("Pengaturan Ayunan")]
    [Tooltip("Kecepatan ayunan kapak")]
    public float swingSpeed = 2.0f;

    [Tooltip("Sudut maksimal ayunan (derajat)")]
    public float maxAngle = 45.0f;

    [Tooltip("Sumbu rotasi ayunan (Biasa sumbu Z atau X)")]
    public Vector3 swingAxis = Vector3.forward; // Default: Sumbu Z (0,0,1)

    private Quaternion startRotation;

    void Start()
    {
        // Simpan posisi rotasi awal kapak
        startRotation = transform.localRotation;
    }

    void Update()
    {
        // Menghitung perubahan sudut menggunakan sin wave
        float angle = Mathf.Sin(Time.time * swingSpeed) * maxAngle;

        // Menerapkan rotasi berdasarkan sudut awal
        transform.localRotation = startRotation * Quaternion.AngleAxis(angle, swingAxis);
    }

    // Mendeteksi benturan fisik (Non-Trigger Collider)
    private void OnCollisionEnter(Collision collision)
    {
        CheckAndKillPlayer(collision.gameObject);
    }

    // Mendeteksi benturan sensor (Is Trigger Collider)
    private void OnTriggerEnter(Collider other)
    {
        CheckAndKillPlayer(other.gameObject);
    }

    private void CheckAndKillPlayer(GameObject target)
    {
        // Memeriksa apakah objek yang ditabrak adalah Player
        if (target.CompareTag("Player"))
        {
            Debug.Log("Player terkena kapak! Restarting...");
            RestartLevel();
        }
    }

    void RestartLevel()
    {
        // Me-reload scene yang sedang aktif saat ini
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}