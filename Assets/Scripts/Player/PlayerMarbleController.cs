using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;

public class PlayerMarbleController : MonoBehaviour
{
    [Header("Pergerakan Dasar")]
    public float moveForce = 15f;
    public float maxSpeed = 10f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Pengaturan Player")]
    public Transform cameraTransform;
    [SerializeField] private float jumpForce = 5f;

    [Header("Sistem Respawn")]
    public float fallThreshold = -10f;

    [Header("Rotasi Visual Bola")]
    [Tooltip("Masukkan child objek Mesh/Model 3D kelereng ke sini")]
    public Transform visualMesh;
    [Tooltip("Radius bola dalam satuan Unity (default Sphere = 0.5)")]
    public float ballRadius = 0.5f;

    [HideInInspector] public Vector2 lookInput;

    public static readonly List<PlayerMarbleController> ActiveMarbles = new List<PlayerMarbleController>();

    private Rigidbody rb;
    private PhotonView photonView;
    private Vector2 moveDir;
    private Vector3 currentRespawnPosition;
    private Vector3 lastPosition;
    private int currentCheckpointIndex = -1;
    private float speedMultiplier = 1f;
    private bool jumpRequested;
    private Coroutine boostCoroutine;

    public bool IsFrozen { get; private set; }
    public int CurrentCheckpointIndex => currentCheckpointIndex;
    public Vector3 CurrentRespawnPosition => currentRespawnPosition;

    public bool IsLocalControlled
    {
        get
        {
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
            {
                return photonView.IsMine;
            }
            return true; // Mode Offline / Testing
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        photonView = GetComponent<PhotonView>();
        currentRespawnPosition = transform.position;
    }

    private void OnEnable()
    {
        if (!ActiveMarbles.Contains(this)) ActiveMarbles.Add(this);
    }

    private void OnDisable()
    {
        ActiveMarbles.Remove(this);
    }

    private void Start()
    {
        lastPosition = transform.position;

        // Setup khusus Mode Online (Photon PUN 2)
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
        {
            string ownerName = photonView.Owner.NickName;
            gameObject.name = string.IsNullOrWhiteSpace(ownerName) ? "Player" : ownerName;

            if (!photonView.IsMine)
            {
                rb.isKinematic = true;
                if (TryGetComponent(out PlayerInput playerInput))
                    playerInput.enabled = false;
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
    }

    private void Update()
    {
        RotateVisualBall(); // Tetap putar visual bola milik lawan di jaringan

        if (!IsLocalControlled) return;

        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }
    }

    private void FixedUpdate()
    {
        if (IsFrozen) return;
        if (!IsLocalControlled) return;

        Vector3 finalMoveDirection;
        if (cameraTransform != null)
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

        ApplyHorizontalMovement(finalMoveDirection);

        if (jumpRequested && IsGrounded())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
        jumpRequested = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsLocalControlled) return;

        if (collision.gameObject.CompareTag("Spike"))
        {
            Respawn();
        }
    }

    // --- PERGERAKAN & FISIKA ---

    private void ApplyHorizontalMovement(Vector3 worldDirection)
    {
        if (IsFrozen) return;

        float currentMaxSpeed = maxSpeed * speedMultiplier;
        float currentMoveForce = moveForce * speedMultiplier;

        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (horizontalVel.magnitude < currentMaxSpeed)
        {
            rb.AddForce(worldDirection * currentMoveForce, ForceMode.Acceleration);
        }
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

    private bool IsGrounded() =>
        Physics.Raycast(transform.position, Vector3.down, 0.6f, groundLayer);

    // --- EFEK SKILL & CHECKPOINT ---

    public void ActivateSpeedBoost(float multiplier, float duration, Vector3 boostDirection)
    {
        if (!IsLocalControlled || IsFrozen) return;

        // Jika sedang boost lalu menginjak boost lagi, reset durasinya
        if (boostCoroutine != null)
        {
            StopCoroutine(boostCoroutine);
        }

        boostCoroutine = StartCoroutine(SpeedBoostRoutine(multiplier, duration, boostDirection));
    }

    private IEnumerator SpeedBoostRoutine(float multiplier, float duration, Vector3 boostDirection)
    {
        speedMultiplier = multiplier;

        // 1. Lonjakan kecepatan instan (2x lipat seketika)
        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float currentSpeed = horizontalVel.magnitude;

        // Jika bola diam/pelan, pakai kecepatan minimal agar tetap terasa melesat
        float targetInstantSpeed = Mathf.Max(currentSpeed * multiplier, maxSpeed * multiplier * 0.85f);

        // Tentukan arah dorongan: arah panah pad, atau arah gerak bola saat ini
        Vector3 dir = boostDirection.sqrMagnitude > 0.01f
            ? boostDirection.normalized
            : (horizontalVel.sqrMagnitude > 0.01f ? horizontalVel.normalized : transform.forward);

        dir.y = 0f;
        dir.Normalize();

        // Terapkan kecepatan baru secara langsung (mempertahankan gravitasi sumbu Y)
        rb.linearVelocity = new Vector3(dir.x * targetInstantSpeed, rb.linearVelocity.y, dir.z * targetInstantSpeed);

        // 2. Tahan efek multiplier selama durasi boost
        yield return new WaitForSeconds(duration);

        // 3. Kembalikan ke kecepatan normal
        speedMultiplier = 1f;
        boostCoroutine = null;
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    public void SetFrozen(bool frozen)
    {
        IsFrozen = frozen;
        if (frozen && rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void ApplyExternalKnockback(Vector3 force)
    {
        if (rb != null && !rb.isKinematic)
        {
            rb.AddForce(force, ForceMode.Impulse);
        }
    }

    public void UpdateCheckpoint(Vector3 newSpawnPoint, int checkpointIndex)
    {
        if (checkpointIndex > currentCheckpointIndex)
        {
            currentRespawnPosition = newSpawnPoint;
            currentCheckpointIndex = checkpointIndex;
        }
    }

    public void Respawn()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = currentRespawnPosition;
    }

    public bool IsLocallySimulated() => IsLocalControlled;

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