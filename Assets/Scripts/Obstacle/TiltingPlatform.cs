using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TiltingPlatform : MonoBehaviour
{
    public enum TiltAxis { SumbuX, SumbuZ }

    [Header("Pengaturan Rotasi")]
    [Tooltip("Sumbu putar platform (SumbuZ untuk miring kiri-kanan, SumbuX untuk depan-belakang)")]
    public TiltAxis tiltAxis = TiltAxis.SumbuZ;

    [Tooltip("Setengah panjang/lebar platform dari titik pivot ke ujung terjauh (dalam meter)")]
    public float platformHalfSize = 3.0f;

    [Tooltip("Batas sudut kemiringan maksimal (dalam derajat)")]
    public float maxTiltAngle = 35f;

    [Tooltip("Kecepatan platform miring saat diinjak player")]
    public float tiltSpeed = 45f;

    [Tooltip("Kecepatan platform kembali sejajar saat kosong")]
    public float returnSpeed = 30f;

    [Header("Pengaturan Area Deteksi Atas")]
    [Tooltip("Ukuran kotak sensor di atas platform (X, Y, Z)")]
    public Vector3 detectionBoxSize = new Vector3(6f, 1.5f, 4f);

    [Tooltip("Posisi offset kotak sensor dari pivot (naikkan Y agar berada tepat di atas permukaan)")]
    public Vector3 detectionBoxOffset = new Vector3(0f, 0.8f, 0f);

    [Tooltip("Layer milik objek Player (Sangat disarankan memilih layer Player)")]
    public LayerMask playerLayer = ~0;

    [Tooltip("Tag milik objek Player")]
    public string playerTag = "Player";

    private Rigidbody rb;
    private Quaternion initialRotation;
    private float currentAngle = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate; // Membuat rotasi jauh lebih mulus

        initialRotation = transform.rotation;
    }

    void FixedUpdate()
    {
        // Hitung posisi dan rotasi dunia untuk kotak deteksi di atas platform
        Vector3 boxCenter = transform.TransformPoint(detectionBoxOffset);
        Vector3 halfExtents = Vector3.Scale(detectionBoxSize * 0.5f, transform.lossyScale);

        // Deteksi semua collider yang berada di dalam area atas platform
        Collider[] hits = Physics.OverlapBox(boxCenter, halfExtents, transform.rotation, playerLayer);

        float totalNormalizedOffset = 0f;
        int playerCount = 0;

        foreach (Collider hit in hits)
        {
            if (hit.CompareTag(playerTag))
            {
                // Ubah posisi player menjadi koordinat lokal relatif terhadap pivot
                Vector3 localPos = transform.InverseTransformPoint(hit.transform.position);

                // Bagi dengan platformHalfSize agar nilai di ujung terjauh tepat bernilai 1 atau -1
                float rawOffset = (tiltAxis == TiltAxis.SumbuZ) ? -localPos.x : localPos.z;
                float normalizedOffset = Mathf.Clamp(rawOffset / Mathf.Max(0.1f, platformHalfSize), -1f, 1f);

                totalNormalizedOffset += normalizedOffset;
                playerCount++;
            }
        }

        if (playerCount > 0)
        {
            // Rata-ratakan beban jika ada lebih dari 1 player
            float averageTilt = Mathf.Clamp(totalNormalizedOffset / playerCount, -1f, 1f);
            float targetAngle = averageTilt * maxTiltAngle;

            // Gerakkan sudut secara halus tanpa putus-putus
            currentAngle = Mathf.MoveTowards(
                currentAngle,
                targetAngle,
                tiltSpeed * Mathf.Max(0.2f, Mathf.Abs(averageTilt)) * Time.fixedDeltaTime
            );
        }
        else
        {
            // Kembalikan ke posisi sejajar (0 derajat) saat tidak ada player di area deteksi
            currentAngle = Mathf.MoveTowards(currentAngle, 0f, returnSpeed * Time.fixedDeltaTime);
        }

        // Terapkan rotasi ke Rigidbody
        Vector3 rotationEuler = (tiltAxis == TiltAxis.SumbuZ)
            ? new Vector3(0f, 0f, currentAngle)
            : new Vector3(currentAngle, 0f, 0f);

        rb.MoveRotation(initialRotation * Quaternion.Euler(rotationEuler));
    }

    // Visualisasi kotak sensor berwarna hijau di Scene View agar mudah diatur
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
        Matrix4x4 rotationMatrix = Matrix4x4.TRS(
            transform.TransformPoint(detectionBoxOffset),
            transform.rotation,
            transform.lossyScale
        );
        Gizmos.matrix = rotationMatrix;
        Gizmos.DrawCube(Vector3.zero, detectionBoxSize);
        Gizmos.DrawWireCube(Vector3.zero, detectionBoxSize);
    }
}