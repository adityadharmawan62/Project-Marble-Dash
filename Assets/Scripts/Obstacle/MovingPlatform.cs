using UnityEngine;
using Photon.Pun;

public class MovingPlatform : MonoBehaviour
{
    [Header("Pengaturan Gerakan")]
    [Tooltip("Jarak pergerakan platform dari titik awal (X, Y, Z)")]
    public Vector3 moveOffset = new Vector3(5f, 0f, 0f);
    public float speed = 1.5f;
    public float initialDelay = 0f;

    private Vector3 startPos;
    private Vector3 targetPos;
    private float journeyLength;

    private void Start()
    {
        startPos = transform.position;
        targetPos = startPos + moveOffset;
        journeyLength = moveOffset.magnitude;
    }

    private void Update()
    {
        if (journeyLength <= 0.001f || speed <= 0f) return;

        double currentTime = (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            ? PhotonNetwork.Time
            : Time.timeAsDouble;

        double elapsedTime = currentTime - initialDelay;
        
        // Jarak tempuh total berdasarkan waktu server
        double distanceCovered = elapsedTime * speed;
        
        // PingPong nilai antara 0 dan journeyLength secara presisi
        double cycle = journeyLength * 2.0;
        double mod = ((distanceCovered % cycle) + cycle) % cycle;
        float pingPongDist = (float)(mod <= journeyLength ? mod : cycle - mod);

        float t = pingPongDist / journeyLength;
        transform.position = Vector3.Lerp(startPos, targetPos, t);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.TryGetComponent(out PlayerMarbleController player))
        {
            if (player.IsLocalControlled)
            {
                collision.gameObject.transform.SetParent(transform);
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.TryGetComponent(out PlayerMarbleController player))
        {
            if (player.IsLocalControlled)
            {
                collision.gameObject.transform.SetParent(null);
            }
        }
    }
}