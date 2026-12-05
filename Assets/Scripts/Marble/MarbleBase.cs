// using UnityEngine;
// using System.Collections.Generic;

// public abstract class MarbleBase : MonoBehaviour
// {
//     [Header("Pergerakan Dasar")]
//     public float moveForce = 15f;
//     public float maxSpeed = 10f;
//     [SerializeField] protected LayerMask groundLayer;

//     [Header("Sistem Respawn")]
//     public float fallThreshold = -10f;

//     [Header("Rotasi Visual Bola")]
//     [Tooltip("Masukkan child objek Mesh/Model 3D kelereng ke sini")]
//     public Transform visualMesh;
//     [Tooltip("Radius bola dalam satuan Unity (default Sphere = 0.5)")]
//     public float ballRadius = 0.5f;

//     protected Rigidbody rb;
//     protected Vector2 moveDir;
//     protected Vector3 currentRespawnPosition;
//     protected int currentCheckpointIndex = -1;

//     private Vector3 lastPosition;

//     // Tambahkan field ini di dalam MarbleBase:
//     protected float speedMultiplier = 1f;
//     public bool IsFrozen { get; private set; }

//     public static readonly List<MarbleBase> ActiveMarbles = new List<MarbleBase>();

//     public int CurrentCheckpointIndex => currentCheckpointIndex;
//     public Vector3 CurrentRespawnPosition => currentRespawnPosition;

//     protected virtual void Awake()
//     {
//         rb = GetComponent<Rigidbody>();
//         currentRespawnPosition = transform.position;
//     }

//     protected virtual void OnEnable()
//     {
//         if (!ActiveMarbles.Contains(this)) ActiveMarbles.Add(this);
//     }

//     protected virtual void OnDisable()
//     {
//         ActiveMarbles.Remove(this);
//     }

//     protected virtual void Start()
//     {
//         lastPosition = transform.position;
//     }

//     protected virtual void Update()
//     {
//         RotateVisualBall();
//     }

//     public void SetSpeedMultiplier(float multiplier)
//     {
//         speedMultiplier = multiplier;
//     }

//     public virtual void SetFrozen(bool frozen)
//     {
//         IsFrozen = frozen;
//         if (frozen && rb != null && !rb.isKinematic)
//         {
//             rb.linearVelocity = Vector3.zero;
//             rb.angularVelocity = Vector3.zero;
//         }
//     }

//     public void ApplyExternalKnockback(Vector3 force)
//     {
//         if (rb != null && !rb.isKinematic)
//         {
//             rb.AddForce(force, ForceMode.Impulse);
//         }
//     }

//     protected void ApplyHorizontalMovement(Vector3 worldDirection)
//     {
//         if (IsFrozen) return;

//         float currentMaxSpeed = maxSpeed * speedMultiplier;
//         float currentMoveForce = moveForce * speedMultiplier;

//         Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
//         if (horizontalVel.magnitude < currentMaxSpeed)
//         {
//             rb.AddForce(worldDirection * currentMoveForce, ForceMode.Acceleration);
//         }
//     }

//     private void RotateVisualBall()
//     {
//         if (visualMesh == null || ballRadius <= 0f) return;

//         Vector3 displacement = transform.position - lastPosition;
//         displacement.y = 0f;

//         float distance = displacement.magnitude;
//         if (distance > 0.0001f)
//         {
//             Vector3 rotationAxis = Vector3.Cross(Vector3.up, displacement.normalized);
//             float angle = (distance / (2f * Mathf.PI * ballRadius)) * 360f;
//             visualMesh.Rotate(rotationAxis, angle, Space.World);
//         }

//         lastPosition = transform.position;
//     }

//     protected bool IsGrounded() =>
//         Physics.Raycast(transform.position, Vector3.down, 0.6f, groundLayer);

//     public void UpdateCheckpoint(Vector3 newSpawnPoint, int checkpointIndex)
//     {
//         if (checkpointIndex > currentCheckpointIndex)
//         {
//             currentRespawnPosition = newSpawnPoint;
//             currentCheckpointIndex = checkpointIndex;
//         }
//     }

//     public virtual void Respawn()
//     {
//         rb.linearVelocity = Vector3.zero;
//         rb.angularVelocity = Vector3.zero;
//         transform.position = currentRespawnPosition;
//     }

//     // Helper untuk mengetahui apakah objek ini dikontrol secara lokal (Player lokal atau NPC)
//     public virtual bool IsLocallySimulated()
//     {
//         return true;
//     }
// }