using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;

public class PlayerMarbleController : MarbleBase
{
    [Header("Pengaturan Player")]
    public Transform cameraTransform;
    [SerializeField] private float jumpForce = 5f;

    [HideInInspector] public Vector2 lookInput;

    private PhotonView photonView;
    private bool jumpRequested;

    public bool IsLocalControlled
    {
        get
        {
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
            {
                return photonView.IsMine;
            }
            return true; // Mode Offline
        }
    }

    protected override void Awake()
    {
        base.Awake();
        photonView = GetComponent<PhotonView>();
    }

    protected override void Start()
    {
        base.Start();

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

    protected override void Update()
    {
        base.Update(); // Tetap putar visual bola milik lawan di jaringan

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