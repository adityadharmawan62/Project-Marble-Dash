using UnityEngine;
using Photon.Pun;

public class RotatingObstacle : MonoBehaviour
{
    [Header("Pengaturan Rotasi")]
    public float rotationSpeed = 100f;
    public Vector3 rotationAxis = Vector3.up;
    public Space spaceType = Space.Self;

    private Quaternion startRotation;

    private void Start()
    {
        startRotation = (spaceType == Space.Self) ? transform.localRotation : transform.rotation;
    }

    private void Update()
    {
        double currentTime = (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            ? PhotonNetwork.Time
            : Time.timeAsDouble;

        // Gunakan modulo 360 agar nilai float sudut tetap kecil dan presisi
        double totalDegrees = (currentTime * rotationSpeed) % 360.0;
        float angle = (float)totalDegrees;

        Quaternion offsetRot = Quaternion.AngleAxis(angle, rotationAxis.normalized);

        if (spaceType == Space.Self)
        {
            transform.localRotation = startRotation * offsetRot;
        }
        else
        {
            transform.rotation = offsetRot * startRotation;
        }
    }
}