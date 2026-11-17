using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;

public class MarbleController : MonoBehaviour
{
    [Header("Tipe Karakter")]
    public bool isPlayer = true; // Centang untuk Player, hilangkan untuk NPC

    [Header("Pergerakan")]
    public float moveForce = 15f;
    public float maxSpeed = 10f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Pengaturan NPC (Abaikan jika Player)")]
    public Transform finishLine; // Titik tujuan garis finish untuk NPC

    [Header("Sistem Respawn")]
    public float fallThreshold = -10f; // Batas Y dimana objek dianggap "jatuh" dan harus respawn

    private Rigidbody rb;
    private Vector2 moveDir;
    private bool jumpRequested;
    private NavMeshAgent agent;

    // --- Variabel Checkpoint ---
    private Vector3 currentRespawnPosition;
    private int currentCheckpointIndex = -1; // -1 artinya belum melewati checkpoint satupun

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Simpan posisi awal sebagai titik respawn default
        currentRespawnPosition = transform.position;

        // Inisialisasi khusus NPC
        if (!isPlayer)
        {
            agent = GetComponent<NavMeshAgent>();
            
            // Tambahkan komponen NavMeshAgent otomatis jika belum ada di Inspector
            if (agent == null)
                agent = gameObject.AddComponent<NavMeshAgent>();

            // Matikan update posisi dan rotasi bawaan NavMeshAgent
            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.autoTraverseOffMeshLink = false;
        }
    }

    private void Update()
    {
        // --- Cek apakah jatuh ---
        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }

        // Logika AI NPC dijalankan di Update
        if (!isPlayer && finishLine != null && agent != null)
        {
            // Sinkronisasi posisi NavMeshAgent imajiner ke posisi fisik bola saat ini
            agent.nextPosition = transform.position;
            
            // Perintahkan agent mencari jalan ke garis finish
            agent.SetDestination(finishLine.position);

            // Hitung arah gerak (dari posisi saat ini ke titik jalur NavMesh terdekat)
            if (agent.pathPending == false && agent.remainingDistance > 0.1f)
            {
                Vector3 direction = (agent.steeringTarget - transform.position).normalized;
                moveDir = new Vector2(direction.x, direction.z);
            }
            else
            {
                moveDir = Vector2.zero;
            }

            // Logika Lompat NPC
            if (agent.isOnOffMeshLink && IsGrounded())
            {
                jumpRequested = true;
            }
        }
    }

    private void FixedUpdate()
    {
        // Gerak: x = kanan/kiri, y (input) = maju/mundur (sumbu Z)
        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (horizontalVel.magnitude < maxSpeed)
            rb.AddForce(new Vector3(moveDir.x, 0f, moveDir.y) * moveForce, ForceMode.Acceleration);

        // Lompat
        if (jumpRequested && IsGrounded())
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        jumpRequested = false;
    }

    // Cek tanah: Raycast tipis tepat di bawah bola
    private bool IsGrounded() =>
        Physics.Raycast(transform.position, Vector3.down, 0.6f, groundLayer);

    // --- LOGIKA RESPAWN ---
    public void UpdateCheckpoint(Vector3 newSpawnPoint, int checkpointIndex)
    {
        // Hanya update jika checkpoint yang ditabrak memiliki urutan lebih besar (lebih maju)
        if (checkpointIndex > currentCheckpointIndex)
        {
            currentRespawnPosition = newSpawnPoint;
            currentCheckpointIndex = checkpointIndex;
            Debug.Log(gameObject.name + " mencapai checkpoint " + checkpointIndex);
        }
    }

    private void Respawn()
    {
        // Reset kecepatan (wajib agar bola tidak respawn sambil meluncur cepat ke bawah)
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Pindahkan posisi ke checkpoint terakhir
        transform.position = currentRespawnPosition;

        // Jika ini NPC, sinkronkan NavMeshAgent secara paksa agar tidak bingung
        if (!isPlayer && agent != null)
        {
            agent.Warp(currentRespawnPosition);
        }

        Debug.Log(gameObject.name + " telah Respawn!");
    }


    // --- INPUT SYSTEM UNTUK PLAYER ---
    public void OnMove(InputValue value)
    {
        if (isPlayer)
        {
            moveDir = value.Get<Vector2>();
        }
    }

    public void OnJump(InputValue value)
    {
        if (isPlayer && value.isPressed) 
        {
            jumpRequested = true;
        }
    }
}