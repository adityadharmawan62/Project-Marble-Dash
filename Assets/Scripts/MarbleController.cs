using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;

public class MarbleController : MonoBehaviour
{
    [Header("Tipe Karakter")]
    public bool isPlayer = true; // Centang untuk Player, hilangkan untuk NPC

    [Header("Referensi Kamera (Khusus Player)")]
    public Transform cameraTransform; // Masukkan Main Camera ke sini via Inspector

    [Header("Pergerakan")]
    public float moveForce = 15f;
    public float maxSpeed = 10f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Pengaturan NPC (Abaikan jika Player)")]
    public Transform finishLine;

    [Header("Lompat NPC lewat NavMeshLink")]
    [SerializeField] private float npcJumpExtraHeight = 1f; // tinggi lengkung lompatan di atas titik tertinggi
    [SerializeField] private float npcJumpTimeout = 3f;     // batas waktu lompatan sebelum dianggap selesai

    [Header("Sistem Respawn")]
    public float fallThreshold = -10f;

    // Variabel untuk menyimpan input rotasi kamera yang akan dibaca CameraController
    [HideInInspector] public Vector2 lookInput;

    private Rigidbody rb;
    private Vector2 moveDir;
    private bool jumpRequested;
    private NavMeshAgent agent;

    private Vector3 currentRespawnPosition;
    private int currentCheckpointIndex = -1;
    private float repathTimer;

    // State lompatan NPC
    private bool isJumpingLink;
    private float jumpTimer;
    private Vector3 jumpTarget;
    private float defaultLinearDamping;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        defaultLinearDamping = rb.linearDamping;
        currentRespawnPosition = transform.position;

        if (!isPlayer)
        {
            agent = GetComponent<NavMeshAgent>();

            if (agent == null)
                agent = gameObject.AddComponent<NavMeshAgent>();

            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.autoTraverseOffMeshLink = false; // lompatan ditangani manual lewat fisika
        }
        else
        {
            // Cari kamera utama otomatis jika belum di-set di Inspector
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }
    }

    private void Start()
    {
        if (!isPlayer && agent != null && finishLine != null)
        {
            agent.baseOffset = 0.5f; // samakan dengan radius bola
            agent.SetDestination(finishLine.position);
        }
    }

    private void Update()
    {
        if (transform.position.y < fallThreshold) Respawn();

        // Sedang melompat: hanya pantau pendaratan
        if (!isPlayer && agent != null && isJumpingLink)
        {
            HandleLinkJump();
            return;
        }

        if (!isPlayer && finishLine != null && agent != null && agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;

            // Agent sudah sampai di awal NavMeshLink -> lompat
            if (agent.isOnOffMeshLink)
            {
                StartLinkJump();
                return;
            }

            // perbarui tujuan tiap 0.5 detik saja
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                agent.SetDestination(finishLine.position);
                repathTimer = 0.5f;
            }

            if (!agent.pathPending)
            {
                if (agent.remainingDistance > 0.5f)
                {
                    Vector3 dir = agent.steeringTarget - transform.position;
                    dir.y = 0f;
                    dir.Normalize();
                    moveDir = new Vector2(dir.x, dir.z);
                }
                else
                {
                    moveDir = Vector2.zero;
                }
            }
            // kalau masih pending, moveDir lama dipertahankan
        }
    }

    private void FixedUpdate()
    {
        // Saat melompat, kecepatan sudah diatur sekali di StartLinkJump
        if (isJumpingLink) return;

        Vector3 finalMoveDirection = Vector3.zero;

        // Jika ini Player dan ada kamera
        if (isPlayer && cameraTransform != null)
        {
            // Ambil arah depan dan kanan dari kamera
            Vector3 camForward = cameraTransform.forward;
            Vector3 camRight = cameraTransform.right;

            // Ratakan di sumbu Y agar dorongan bola tidak terbang ke atas / menembus tanah
            camForward.y = 0f;
            camRight.y = 0f;

            camForward.Normalize();
            camRight.Normalize();

            // Gabungkan arah kamera dengan input player (W/S untuk maju/mundur, A/D untuk kiri/kanan)
            finalMoveDirection = (camForward * moveDir.y + camRight * moveDir.x).normalized;
        }
        else
        {
            // Untuk NPC atau jika tidak ada kamera, gunakan pergerakan global (X dan Z biasa)
            finalMoveDirection = new Vector3(moveDir.x, 0f, moveDir.y).normalized;
        }

        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (horizontalVel.magnitude < maxSpeed)
            rb.AddForce(finalMoveDirection * moveForce, ForceMode.Acceleration);

        // Lompat
        if (jumpRequested && IsGrounded())
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        jumpRequested = false;
    }

    // --- LOMPATAN NPC ---
    private void StartLinkJump()
    {
        OffMeshLinkData link = agent.currentOffMeshLinkData;

        Vector3 start = transform.position;
        Vector3 end = link.endPos + Vector3.up * agent.baseOffset; // titik tengah bola di tujuan
        jumpTarget = end;

        // Hitung kecepatan awal untuk lengkung lompatan (proyektil)
        float g = Mathf.Max(-Physics.gravity.y, 0.01f);
        float apex = Mathf.Max(start.y, end.y) + npcJumpExtraHeight;

        float vy = Mathf.Sqrt(2f * g * (apex - start.y));
        float tUp = vy / g;
        float tDown = Mathf.Sqrt(2f * (apex - end.y) / g);
        float totalTime = tUp + tDown;

        Vector3 flat = end - start;
        flat.y = 0f;

        Vector3 velocity = flat / totalTime;
        velocity.y = vy;

        rb.linearDamping = 0f; // matikan damping agar lengkung lompatan tidak terpotong
        rb.linearVelocity = velocity;

        isJumpingLink = true;
        jumpTimer = 0f;
    }

    private void HandleLinkJump()
    {
        jumpTimer += Time.deltaTime;

        Vector3 flatDelta = jumpTarget - transform.position;
        flatDelta.y = 0f;

        bool landedNearTarget = jumpTimer > 0.3f && IsGrounded() && flatDelta.magnitude < 1.5f;

        if (landedNearTarget || jumpTimer > npcJumpTimeout)
            EndLinkJump();
    }

    private void EndLinkJump()
    {
        isJumpingLink = false;
        rb.linearDamping = defaultLinearDamping;

        if (agent != null)
        {
            if (agent.isOnOffMeshLink) agent.CompleteOffMeshLink();
            agent.nextPosition = transform.position;
        }
    }

    private bool IsGrounded() =>
        Physics.Raycast(transform.position, Vector3.down, 0.6f, groundLayer);

    public void UpdateCheckpoint(Vector3 newSpawnPoint, int checkpointIndex)
    {
        if (checkpointIndex > currentCheckpointIndex)
        {
            currentRespawnPosition = newSpawnPoint;
            currentCheckpointIndex = checkpointIndex;
        }
    }

    private void Respawn()
    {
        if (isJumpingLink)
        {
            isJumpingLink = false;
            rb.linearDamping = defaultLinearDamping;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = currentRespawnPosition;

        if (!isPlayer && agent != null)
        {
            agent.Warp(currentRespawnPosition);
        }
    }

    // --- INPUT SYSTEM METHODS ---
    public void OnMove(InputValue value)
    {
        if (isPlayer) moveDir = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (isPlayer && value.isPressed) jumpRequested = true;
    }

    // Method baru untuk menangkap input pergeseran mouse
    public void OnLook(InputValue value)
    {
        if (isPlayer) lookInput = value.Get<Vector2>();
    }
}