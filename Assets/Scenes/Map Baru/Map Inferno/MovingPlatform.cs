using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [Header("Pengaturan Gerakan")]
    [Tooltip("Jarak pergerakan platform dari titik awal (X, Y, Z)")]
    public Vector3 moveOffset = new Vector3(5f, 0f, 0f); // Default 5 unit ke arah X
    public float speed = 1.5f; // Kecepatan bergerak (buat kecil agar gerak pelan)

    private Vector3 startPos;
    private Vector3 targetPos;
    private bool movingToTarget = true;

    void Start()
    {
        // Simpan posisi awal dan tentukan posisi tujuan
        startPos = transform.position;
        targetPos = startPos + moveOffset;
    }

    void Update()
    {
        // Menggerakkan platform menuju titik tujuan
        Vector3 destination = movingToTarget ? targetPos : startPos;
        transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);

        // Ubah arah pergerakan setelah mencapai titik tujuan
        if (Vector3.Distance(transform.position, destination) < 0.01f)
        {
            movingToTarget = !movingToTarget;
        }
    }

    // Menempelkan karakter ke platform saat berdiri di atasnya
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            collision.gameObject.transform.SetParent(transform);
        }
    }

    // Melepaskan karakter dari platform saat melompat / keluar
    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            collision.gameObject.transform.SetParent(null);
        }
    }
}