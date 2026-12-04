using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class SkillBullet : MonoBehaviour
{
    [SerializeField] private float speed = 18f;
    [SerializeField] private float lifeTime = 5f;
    [SerializeField] private float playerBounceForce = 15f;

    private MarbleBase owner;
    private Rigidbody rb;
    private Vector3 currentVelocity;

    public void Initialize(MarbleBase shooter, Vector3 direction)
    {
        owner = shooter;
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;

        // Abaikan tabrakan awal dengan penembak
        if (owner != null && owner.TryGetComponent(out Collider ownerCol))
        {
            Physics.IgnoreCollision(GetComponent<Collider>(), ownerCol, true);
        }

        direction.y = 0f;
        currentVelocity = direction.normalized * speed;
        rb.linearVelocity = currentVelocity;

        Destroy(gameObject, lifeTime);
    }

    private void FixedUpdate()
    {
        // Jaga agar kecepatan peluru tetap konstan di bidang horizontal selama 5 detik
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.sqrMagnitude > 0.01f)
        {
            currentVelocity = flatVel.normalized * speed;
        }
        rb.linearVelocity = currentVelocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Hitung arah pantulan menggunakan Vector3.Reflect terhadap permukaan tembok/player
        if (collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            normal.y = 0f;
            if (normal.sqrMagnitude > 0.001f)
            {
                normal.Normalize();
                currentVelocity = Vector3.Reflect(currentVelocity.normalized, normal) * speed;
                rb.linearVelocity = currentVelocity;
            }
        }

        // Jika menabrak Player / NPC lain, berikan efek pantulan tambahan pada target
        if (collision.gameObject.TryGetComponent(out MarbleBase hitMarble) && hitMarble != owner)
        {
            Vector3 pushDir = (hitMarble.transform.position - transform.position);
            pushDir.y = 0f;
            pushDir.Normalize();

            hitMarble.ApplyExternalKnockback((pushDir + Vector3.up * 0.2f).normalized * playerBounceForce);
        }
    }
}