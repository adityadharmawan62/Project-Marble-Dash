using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class MarbleController : MonoBehaviour
{
    public float moveForce;
    public float maxSpeed;
    [SerializeField] private float jumpForce;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody rb;
    private Vector2 moveDir;
    private bool jumpRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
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

    // Cek tanah: SphereCast tipis tepat di bawah bola
    private bool IsGrounded() =>
        Physics.Raycast(transform.position, Vector3.down, 0.5f, groundLayer);

    public void OnMove(InputValue value)
    {
        moveDir = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed) 
            jumpRequested = true;
    }
}