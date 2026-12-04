using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;
using Photon.Pun;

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
    [SerializeField] private float npcJumpExtraHeight = 1f;
    [SerializeField] private float npcJumpTimeout = 3f;

    [Header("Sistem Respawn")]
    public float fallThreshold = -10f;

    [Header("Rotasi Visual Bola")]
    [Tooltip("Masukkan child objek Mesh/Model 3D kelereng ke sini")]
    public Transform visualMesh;
    [Tooltip("Radius bola dalam satuan Unity (default Sphere = 0.5)")]
    public float ballRadius = 0.5f;

    private Vector3 lastPosition;

    [HideInInspector] public Vector2 lookInput;

    private Rigidbody rb;
    private Vector2 moveDir;
    private bool jumpRequested;
    private NavMeshAgent agent;
    private PhotonView photonView;

    private Vector3 currentRespawnPosition;
    private int currentCheckpointIndex = -1;
    private float repathTimer;

    // State lompatan NPC
    private bool isJumpingLink;
    private float jumpTimer;
    private Vector3 jumpTarget;
    private float defaultLinearDamping;

    // Mengecek apakah objek ini dikendalikan oleh klien lokal
    public bool IsLocalControlled
    {
        get
        {
            if (!isPlayer) return false;
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
            {
                return photonView.IsMine;
            }
            return true; // Mode Offline (AI)
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        photonView = GetComponent<PhotonView>();
        defaultLinearDamping = rb.linearDamping;
        currentRespawnPosition = transform.position;
    }

    private void Start()
    {
        lastPosition = transform.position;

        // Setup khusus Mode Online (Photon PUN 2)
        if (isPlayer && PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
        {
            string ownerName = photonView.Owner.NickName;
            gameObject.name = string.IsNullOrWhiteSpace(ownerName) ? "Player" : ownerName;

            if (!photonView.IsMine)
            {
                rb.isKinematic = true;
                PlayerInput playerInput = GetComponent<PlayerInput>();
                if (playerInput != null) playerInput.enabled = false;
                return;
            }
        }

        if (IsLocalControlled)
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null && cameraTransform.TryGetComponent(out CameraController camCtrl))
            {
                camCtrl.SetTarget(transform);
            }
        }

        // Inisialisasi NPC dipindahkan ke Start() setelah isPlayer & finishLine di-set oleh LevelGameManager
        if (!isPlayer)
        {
            InitializeNPC();
        }
    }

    public void InitializeNPC()
    {
        isPlayer = false;

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null) playerInput.enabled = false;

        agent = GetComponent<NavMeshAgent>();
        if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.autoTraverseOffMeshLink = false;
        agent.baseOffset = 0f;
        agent.speed = maxSpeed;

        // Cari permukaan NavMesh tepat di bawah bagian dasar bola
        Vector3 groundCheckPos = transform.position - Vector3.up * ballRadius;
        if (NavMesh.SamplePosition(groundCheckPos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError($"[MarbleController] Tidak ditemukan NavMesh di sekitar {groundCheckPos}!");
            return;
        }

        if (agent.isOnNavMesh && finishLine != null)
        {
            agent.SetDestination(finishLine.position);
        }
    }

    private void Update()
    {
        RotateVisualBall();

        // Abaikan update logika jika ini adalah bola pemain lawan di jaringan
        if (isPlayer && !IsLocalControlled) return;

        if (transform.position.y < fallThreshold) Respawn();

        if (!isPlayer && agent != null && isJumpingLink)
        {
            HandleLinkJump();
            return;
        }

        if (!isPlayer && finishLine != null && agent != null)
        {
            Vector3 bottomOfBall = transform.position - Vector3.up * ballRadius;

            if (!agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(bottomOfBall, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    agent.Warp(hit.position);
                    agent.SetDestination(finishLine.position);
                }
                return;
            }

            // Sinkronkan nextPosition dengan bagian bawah bola (menyentuh lantai NavMesh biru)
            agent.nextPosition = bottomOfBall;

            Debug.Log($"{name} status={agent.pathStatus} onLink={agent.isOnOffMeshLink} sisa={agent.remainingDistance:F1}");

            if (agent.isOnOffMeshLink)
            {
                StartLinkJump();
                return;
            }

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
        }
    }

    private void FixedUpdate()
    {
        // Abaikan fisika jika ini bola pemain lawan
        if (isPlayer && !IsLocalControlled) return;
        if (isJumpingLink) return;

        Vector3 finalMoveDirection = Vector3.zero;

        if (isPlayer && cameraTransform != null)
        {
            Vector3 camForward = cameraTransform.forward;
            Vector3 camRight = cameraTransform.right;

            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            finalMoveDirection = (camForward * moveDir.y + camRight * moveDir.x).normalized;
        }
        else
        {
            finalMoveDirection = new Vector3(moveDir.x, 0f, moveDir.y).normalized;
        }

        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (horizontalVel.magnitude < maxSpeed)
            rb.AddForce(finalMoveDirection * moveForce, ForceMode.Acceleration);

        if (jumpRequested && IsGrounded())
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        jumpRequested = false;
    }

    private void RotateVisualBall()
    {
        if (visualMesh == null || ballRadius <= 0f) return;

        Vector3 displacement = transform.position - lastPosition;
        displacement.y = 0f;

        float distance = displacement.magnitude;
        if (distance > 0.0001f)
        {
            Vector3 rotationAxis = Vector3.Cross(Vector3.up, displacement.normalized);
            float angle = (distance / (2f * Mathf.PI * ballRadius)) * 360f;
            visualMesh.Rotate(rotationAxis, angle, Space.World);
        }

        lastPosition = transform.position;
    }

    // --- DETEKSI RINTANGAN SPIKE ---
    private void OnCollisionEnter(Collision collision)
    {
        // Abaikan jika ini bola pemain lawan di mode online
        if (isPlayer && !IsLocalControlled) return;

        if (collision.gameObject.CompareTag("Spike"))
        {
            Respawn();
        }
    }

    // --- LOMPATAN NPC ---
    private void StartLinkJump()
    {
        OffMeshLinkData link = agent.currentOffMeshLinkData;

        Vector3 start = transform.position;
        Vector3 end = link.endPos + Vector3.up * agent.baseOffset;
        jumpTarget = end;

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

        rb.linearDamping = 0f;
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
        if (IsLocalControlled) moveDir = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (IsLocalControlled && value.isPressed) jumpRequested = true;
    }

    public void OnLook(InputValue value)
    {
        if (IsLocalControlled) lookInput = value.Get<Vector2>();
    }
}