using UnityEngine;
using Photon.Pun;

public class SkillBullet : MonoBehaviour
{
    [SerializeField] private float bulletSpeed = 18f;
    [SerializeField] private float lifeTime = 5f;

    private PlayerMarbleController owner;
    private Rigidbody rb;
    private Vector3 currentDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Initialize(PlayerMarbleController ownerMarble, Vector3 direction)
    {
        owner = ownerMarble;
        currentDirection = new Vector3(direction.x, 0f, direction.z).normalized;
        rb.linearVelocity = currentDirection * bulletSpeed;

        // Pastikan peluru tidak bertabrakan dengan pemilik saat baru ditembakkan
        if (owner != null && owner.TryGetComponent(out Collider ownerCol) && TryGetComponent(out Collider myCol))
        {
            Physics.IgnoreCollision(myCol, ownerCol, true);
        }

        Destroy(gameObject, lifeTime);
    }

    private void FixedUpdate()
    {
        // Jaga kecepatan konstan dan tetap horizontal setelah memantul
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.sqrMagnitude > 0.01f)
        {
            currentDirection = flatVel.normalized;
        }
        rb.linearVelocity = currentDirection * bulletSpeed;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Pantulkan arah secara matematis agar pantulan terhadap tembok & player selalu tajam
        if (collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            normal.y = 0f;
            if (normal.sqrMagnitude > 0.001f)
            {
                currentDirection = Vector3.Reflect(currentDirection, normal.normalized).normalized;
                rb.linearVelocity = currentDirection * bulletSpeed;
            }
        }

        // Jika mengenai player/NPC lain -> langsung mati dan kembali ke checkpoint
        PlayerMarbleController hitMarble = collision.gameObject.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble != owner)
        {
            hitMarble.Respawn();
        }
    }
}