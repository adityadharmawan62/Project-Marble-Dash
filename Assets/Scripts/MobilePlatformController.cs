using System.Collections;
using UnityEngine;
using Unity.AI.Navigation; // Pastikan package AI Navigation terpasang

public class MovingPlatformController : MonoBehaviour
{
    [Header("Titik Pergerakan (X, Y, Z)")]
    public Transform startPoint;
    public Transform endPoint;
    public float moveSpeed = 4f;
    public float waitDurationAtEnds = 1.5f;

    [Header("NavMeshLink Masuk & Keluar")]
    [Tooltip("NavMeshLink dari Ground Awal -> ke atas Platform")]
    public NavMeshLink boardLink;
    [Tooltip("NavMeshLink dari atas Platform -> ke Ground Seberang")]
    public NavMeshLink exitLink;

    public Vector3 DeltaPosition { get; private set; }
    public bool IsAtStart { get; private set; }
    public bool IsAtEnd { get; private set; }

    private Rigidbody rb;
    private Vector3 lastPosition;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void Start()
    {
        if (startPoint != null) transform.position = startPoint.position;
        lastPosition = transform.position;
        StartCoroutine(PlatformRoutine());
    }

    private void FixedUpdate()
    {
        // Hitung perubahan posisi (X, Y, Z) per frame fisika untuk dibawa oleh NPC di atasnya
        DeltaPosition = transform.position - lastPosition;
        lastPosition = transform.position;
    }

    private IEnumerator PlatformRoutine()
    {
        while (true)
        {
            // 1. Berhenti di Titik Awal (Buka akses lompat MASUK, tutup akses lompat KELUAR)
            IsAtStart = true;
            IsAtEnd = false;
            SetLinkState(boardLink, true);
            SetLinkState(exitLink, false);

            yield return new WaitForSeconds(waitDurationAtEnds);

            // 2. Bergerak menuju Titik Tujuan (Tutup kedua link agar NPC tidak melompat saat platform meluncur)
            IsAtStart = false;
            SetLinkState(boardLink, false);
            SetLinkState(exitLink, false);

            yield return StartCoroutine(MoveToTarget(endPoint.position));

            // 3. Berhenti di Titik Tujuan (Tutup akses MASUK, buka akses lompat KELUAR ke seberang)
            IsAtEnd = true;
            SetLinkState(boardLink, false);
            SetLinkState(exitLink, true);

            yield return new WaitForSeconds(waitDurationAtEnds);

            // 4. Bergerak kembali ke Titik Awal
            IsAtEnd = false;
            SetLinkState(boardLink, false);
            SetLinkState(exitLink, false);

            yield return StartCoroutine(MoveToTarget(startPoint.position));
        }
    }

    private IEnumerator MoveToTarget(Vector3 targetPos)
    {
        while (Vector3.Distance(transform.position, targetPos) > 0.02f)
        {
            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.fixedDeltaTime);
            if (rb != null)
                rb.MovePosition(nextPos);
            else
                transform.position = nextPos;

            yield return new WaitForFixedUpdate();
        }
        transform.position = targetPos;
    }

    private void SetLinkState(NavMeshLink link, bool active)
    {
        if (link != null && link.enabled != active)
        {
            link.enabled = active;
        }
    }
}