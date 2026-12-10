using UnityEngine;
using Photon.Pun;

public class SwingingAxe : MonoBehaviour
{
    [Header("Pengaturan Ayunan")]
    public float swingSpeed = 2.0f;
    public float maxAngle = 45.0f;
    public Vector3 swingAxis = Vector3.forward;
    public float phaseOffset = 0f;

    private Quaternion startRotation;

    private void Start()
    {
        startRotation = transform.localRotation;
    }

    private void Update()
    {
        double currentTime = (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            ? PhotonNetwork.Time
            : Time.timeAsDouble;

        // Modulo 2*PI agar input ke Mathf.Sin tidak membengkak seiring waktu
        double twoPi = System.Math.PI * 2.0;
        double rad = ((currentTime * swingSpeed) + phaseOffset) % twoPi;

        float angle = Mathf.Sin((float)rad) * maxAngle;
        transform.localRotation = startRotation * Quaternion.AngleAxis(angle, swingAxis.normalized);
    }
}