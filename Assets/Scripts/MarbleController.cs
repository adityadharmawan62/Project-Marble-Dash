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

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        currentRespawnPosition = transform.position;

        if (!isPlayer)
        {
            agent = GetComponent<NavMeshAgent>();
            
            if (agent == null)
                agent = gameObject.AddComponent<NavMeshAgent>();

            agent.updatePosition = false;
            agent.updateRotation = false;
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

    private void Update()
    {
        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }

        if (!isPlayer && finishLine != null && agent != null)
        {
            agent.nextPosition = transform.position;
            agent.SetDestination(finishLine.position);

            if (agent.pathPending == false && agent.remainingDistance > 0.1f)
            {
                Vector3 direction = (agent.steeringTarget - transform.position).normalized;
                moveDir = new Vector2(direction.x, direction.z);
            }
            else
            {
                moveDir = Vector2.zero;
            }
        }
    }

    private void FixedUpdate()
    {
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