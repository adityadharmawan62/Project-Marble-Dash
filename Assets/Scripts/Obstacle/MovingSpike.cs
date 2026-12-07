using System.Collections;
using UnityEngine;

public class MovingSpike : MonoBehaviour
{
    [Header("Pengaturan Jarak")]
    [Tooltip("Jarak perpindahan spike ke atas dari posisi awal")]
    public float moveDistance = 2.0f;

    [Header("Pengaturan Kecepatan")]
    [Tooltip("Kecepatan spike saat bergerak naik")]
    public float moveUpSpeed = 5.0f;
    [Tooltip("Kecepatan spike saat bergerak turun")]
    public float moveDownSpeed = 2.0f;

    [Header("Pengaturan Waktu Diam (Stay)")]
    [Tooltip("Durasi diam saat berada di puncak (atas) dalam detik")]
    public float stayTopTime = 1.0f;
    [Tooltip("Durasi diam saat berada di posisi awal (bawah) dalam detik")]
    public float stayBottomTime = 1.5f;

    [Header("Opsi Tambahan")]
    [Tooltip("Jeda awal sebelum spike mulai bergerak pertama kali")]
    public float initialDelay = 0.0f;

    private Vector3 startPos;
    private Vector3 topPos;

    void Start()
    {
        // Menyimpan posisi awal sebagai titik bawah
        startPos = transform.position;
        // Menghitung posisi puncak berdasarkan jarak yang ditentukan
        topPos = startPos + Vector3.up * moveDistance;

        // Memulai siklus pergerakan
        StartCoroutine(SpikeRoutine());
    }

    IEnumerator SpikeRoutine()
    {
        // Jeda awal jika diperlukan (berguna untuk membuat pola spike bergantian)
        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(initialDelay);
        }

        while (true)
        {
            // 1. Diam di posisi bawah
            yield return new WaitForSeconds(stayBottomTime);

            // 2. Bergerak naik menuju topPos
            while (Vector3.Distance(transform.position, topPos) > 0.001f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, 
                    topPos, 
                    moveUpSpeed * Time.deltaTime
                );
                yield return null;
            }
            transform.position = topPos; // Memastikan posisi tepat di puncak

            // 3. Diam di posisi atas
            yield return new WaitForSeconds(stayTopTime);

            // 4. Bergerak turun kembali ke startPos
            while (Vector3.Distance(transform.position, startPos) > 0.001f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, 
                    startPos, 
                    moveDownSpeed * Time.deltaTime
                );
                yield return null;
            }
            transform.position = startPos; // Memastikan posisi tepat di bawah
        }
    }

    // Menggambar garis bantu di Scene View agar mudah melihat batas gerak spike
    private void OnDrawGizmosSelected()
    {
        Vector3 basePosition = Application.isPlaying ? startPos : transform.position;
        Vector3 targetPosition = basePosition + Vector3.up * moveDistance;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(basePosition, targetPosition);
        Gizmos.DrawWireSphere(targetPosition, 0.1f);
    }
}