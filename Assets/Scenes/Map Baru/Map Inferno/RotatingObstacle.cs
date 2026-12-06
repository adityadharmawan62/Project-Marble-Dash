using UnityEngine;
using UnityEngine.SceneManagement; // Digunakan untuk me-restart scene saat player mati

public class RotatingObstacle : MonoBehaviour
{
    [Header("Pengaturan Rotasi")]
    [Tooltip("Kecepatan rotasi/putaran obstacle")]
    public float rotationSpeed = 100f;

    [Tooltip("Sumbu rotasi (Default: Vector3.up / Sumbu Y untuk berputar seperti baling-baling)")]
    public Vector3 rotationAxis = Vector3.up;

    [Header("Pengaturan Sumbu Kustom (Opsional)")]
    [Tooltip("Gunakan nilai lokal objek untuk rotasi")]
    public Space spaceType = Space.Self;

    void Update()
    {
        // Memutar objek pada titik pivotnya secara terus-menerus
        transform.Rotate(rotationAxis * rotationSpeed * Time.deltaTime, spaceType);
    }

    // Mendeteksi tabrakan fisik biasa (Non-Trigger Collider)
    private void OnCollisionEnter(Collision collision)
    {
        CheckAndKillPlayer(collision.gameObject);
    }

    // Mendeteksi tabrakan sensor (Is Trigger Collider)
    private void OnTriggerEnter(Collider other)
    {
        CheckAndKillPlayer(other.gameObject);
    }

    private void CheckAndKillPlayer(GameObject target)
    {
        // Memeriksa apakah objek yang ditabrak memiliki Tag "Player"
        if (target.CompareTag("Player"))
        {
            Debug.Log("Player terkena obstacle berputar! Level di-restart.");
            RestartLevel();
        }
    }

    void RestartLevel()
    {
        // Reload scene yang sedang aktif saat ini
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}