using UnityEngine;
using Photon.Pun;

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
    [Tooltip("Jeda awal/pergeseran fase agar pola spike bisa bergantian")]
    public float initialDelay = 0.0f;

    private Vector3 startPos;
    private Vector3 topPos;

    private void Start()
    {
        startPos = transform.position;
        topPos = startPos + Vector3.up * moveDistance;
    }

    private void Update()
    {
        // Hitung durasi masing-masing fase
        double moveUpDuration = (moveUpSpeed > 0f) ? (moveDistance / moveUpSpeed) : 0.0;
        double moveDownDuration = (moveDownSpeed > 0f) ? (moveDistance / moveDownSpeed) : 0.0;
        double totalCycle = stayBottomTime + moveUpDuration + stayTopTime + moveDownDuration;

        if (totalCycle <= 0.0) return;

        double currentTime = (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            ? PhotonNetwork.Time
            : Time.timeAsDouble;

        // Modulo positif agar tetap aman meski currentTime < initialDelay
        double shiftedTime = currentTime - initialDelay;
        double cyclePos = ((shiftedTime % totalCycle) + totalCycle) % totalCycle;

        // Fase 1: Diam di bawah
        if (cyclePos < stayBottomTime)
        {
            transform.position = startPos;
            return;
        }
        cyclePos -= stayBottomTime;

        // Fase 2: Bergerak naik
        if (cyclePos < moveUpDuration)
        {
            float t = (float)(cyclePos / moveUpDuration);
            transform.position = Vector3.Lerp(startPos, topPos, t);
            return;
        }
        cyclePos -= moveUpDuration;

        // Fase 3: Diam di puncak
        if (cyclePos < stayTopTime)
        {
            transform.position = topPos;
            return;
        }
        cyclePos -= stayTopTime;

        // Fase 4: Bergerak turun
        if (moveDownDuration > 0.0)
        {
            float t = (float)(cyclePos / moveDownDuration);
            transform.position = Vector3.Lerp(topPos, startPos, t);
        }
        else
        {
            transform.position = startPos;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 basePosition = Application.isPlaying ? startPos : transform.position;
        Vector3 targetPosition = basePosition + Vector3.up * moveDistance;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(basePosition, targetPosition);
        Gizmos.DrawWireSphere(targetPosition, 0.1f);
    }
}