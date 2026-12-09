using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;

public class PlayerMarbleController : MonoBehaviourPun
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
    private Vector2 moveDir;
    private Vector3 currentRespawnPosition;
    private Vector3 lastPosition;
    private int currentCheckpointIndex = -1;
    private float speedMultiplier = 1f;
    private bool jumpRequested;
    private Coroutine boostCoroutine;
    private Coroutine freezeCoroutine;

    public bool IsFrozen { get; private set; }
    public bool IsProtected { get; set; }
    public bool HasFinished { get; private set; }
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
            return true;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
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
        if (HasFinished) return;

        RotateVisualBall();

        if (!IsLocalControlled) return;

        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }
    }

    private void FixedUpdate()
    {
        if (HasFinished || IsFrozen) return;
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
        if (HasFinished || !IsLocalControlled) return;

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

    // --- EFEK SKILL, RPC JARINGAN & CHECKPOINT ---

    public void ActivateSpeedBoost(float multiplier, float duration, Vector3 boostDirection)
    {
        if (HasFinished || !IsLocalControlled || IsFrozen) return;

        if (boostCoroutine != null)
        {
            StopCoroutine(boostCoroutine);
        }

        boostCoroutine = StartCoroutine(SpeedBoostRoutine(multiplier, duration, boostDirection));
    }

    private IEnumerator SpeedBoostRoutine(float multiplier, float duration, Vector3 boostDirection)
    {
        speedMultiplier = multiplier;

        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float currentSpeed = horizontalVel.magnitude;
        float targetInstantSpeed = Mathf.Max(currentSpeed * multiplier, maxSpeed * multiplier * 0.85f);

        Vector3 dir = boostDirection.sqrMagnitude > 0.01f
            ? boostDirection.normalized
            : (horizontalVel.sqrMagnitude > 0.01f ? horizontalVel.normalized : transform.forward);

        dir.y = 0f;
        dir.Normalize();

        rb.linearVelocity = new Vector3(dir.x * targetInstantSpeed, rb.linearVelocity.y, dir.z * targetInstantSpeed);

        yield return new WaitForSeconds(duration);

        speedMultiplier = 1f;
        boostCoroutine = null;
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    [PunRPC]
    public void RPC_ApplyFreezeDuration(float duration)
    {
        if (HasFinished || !IsLocalControlled || IsProtected) return;

        if (freezeCoroutine != null) StopCoroutine(freezeCoroutine);
        freezeCoroutine = StartCoroutine(FreezeSelfRoutine(duration));
    }

    private IEnumerator FreezeSelfRoutine(float duration)
    {
        SetFrozen(true);
        yield return new WaitForSeconds(duration);
        SetFrozen(false);
        freezeCoroutine = null;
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

    [PunRPC]
    public void RPC_ApplyExternalKnockback(Vector3 force)
    {
        if (HasFinished || !IsLocalControlled || IsProtected) return;
        ApplyExternalKnockback(force);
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

            // Sinkronkan progres checkpoint ke pemain lain agar Missile akurat mengejar pemimpin balapan
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null && photonView.IsMine)
            {
                photonView.RPC(nameof(RPC_SyncCheckpoint), RpcTarget.OthersBuffered, checkpointIndex);
            }
        }
    }

    [PunRPC]
    private void RPC_SyncCheckpoint(int checkpointIndex)
    {
        if (checkpointIndex > currentCheckpointIndex)
        {
            currentCheckpointIndex = checkpointIndex;
        }
    }

    [PunRPC]
    public void RPC_Respawn()
    {
        if (HasFinished || !IsLocalControlled || IsProtected) return;
        Respawn();
    }

    public void Respawn()
    {
        if (HasFinished) return;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = currentRespawnPosition;
    }

    public bool IsLocallySimulated() => IsLocalControlled;

    public void MarkAsFinished()
    {
        if (HasFinished) return;

        HideAndDisableMarble();

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null && photonView.IsMine)
        {
            photonView.RPC(nameof(RPC_SyncFinished), RpcTarget.OthersBuffered);
        }
    }

    [PunRPC]
    private void RPC_SyncFinished()
    {
        HideAndDisableMarble();
    }

    private void HideAndDisableMarble()
    {
        if (HasFinished) return;
        HasFinished = true;
        IsProtected = true;

        // 1. Keluarkan dari daftar target aktif (agar tidak terkena skill Freeze, Missile, dll.)
        ActiveMarbles.Remove(this);

        // 2. Hentikan semua coroutine efek yang sedang berjalan
        StopAllCoroutines();
        IsFrozen = false;
        speedMultiplier = 1f;
        moveDir = Vector2.zero;
        jumpRequested = false;

        // 3. Hentikan total pergerakan fisika & nonaktifkan input
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = true;
        }

        if (TryGetComponent(out PlayerInput playerInput))
        {
            playerInput.enabled = false;
        }

        // 4. Matikan semua Collider agar tidak bisa ditabrak kelereng lain, peluru, atau bom
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        // 5. Sembunyikan seluruh visual mesh, efek trail, dan UI di atas kepala kelereng
        foreach (Renderer rend in GetComponentsInChildren<Renderer>(true))
        {
            rend.enabled = false;
        }

        foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
        {
            canvas.gameObject.SetActive(false);
        }
    }

    // --- INPUT SYSTEM METHODS ---

    public void OnMove(InputValue value)
    {
        if (!HasFinished && IsLocalControlled) moveDir = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (!HasFinished && IsLocalControlled && value.isPressed) jumpRequested = true;
    }

    public void OnLook(InputValue value)
    {
        if (!HasFinished && IsLocalControlled) lookInput = value.Get<Vector2>();
    }
}