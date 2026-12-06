using UnityEngine;
using Photon.Pun;

public class SkillMissile : MonoBehaviour
{
    [Header("Pengaturan Misil")]
    [SerializeField] private float speed = 22f;
    [SerializeField] private float turnSpeed = 6f;
    [SerializeField] private float knockbackForce = 20f;
    [SerializeField] private float upwardLift = 7f;
    [SerializeField] private float maxLifeTime = 8f;

    [Header("Visual Efek")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float explosionDuration = 2f;

    private PlayerMarbleController owner;
    private PlayerMarbleController target;
    private Rigidbody rb;
    private bool hasExploded = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Initialize(PlayerMarbleController ownerMarble, PlayerMarbleController leadingEnemy)
    {
        owner = ownerMarble;
        target = leadingEnemy;
        Destroy(gameObject, maxLifeTime);
    }

    private void FixedUpdate()
    {
        if (target != null)
        {
            Vector3 dirToTarget = (target.transform.position - transform.position).normalized;
            Vector3 newDir = Vector3.RotateTowards(transform.forward, dirToTarget, turnSpeed * Time.fixedDeltaTime, 0f);
            transform.rotation = Quaternion.LookRotation(newDir);
        }

        rb.linearVelocity = transform.forward * speed;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasExploded) return;
        if (other.isTrigger) return; // Abaikan trigger box item / checkpoint

        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null)
        {
            if (hitMarble == owner) return; // Abaikan pemilik misil

            hasExploded = true;
            Vector3 pushDir = (hitMarble.transform.position - transform.position).normalized;
            pushDir.y = 0f;
            hitMarble.ApplyExternalKnockback(pushDir * knockbackForce + Vector3.up * upwardLift);

            SpawnExplosionEffect();
            DestroySelf();
        }
        else if (!other.CompareTag("Ground"))
        {
            // Menabrak tembok / obstacle -> meledak
            hasExploded = true;
            SpawnExplosionEffect();
            DestroySelf();
        }
    }

    private void SpawnExplosionEffect()
    {
        if (explosionPrefab == null) return;

        GameObject vfx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        Destroy(vfx, explosionDuration);
    }

    private void DestroySelf()
    {
        if (PhotonNetwork.IsConnected && TryGetComponent(out PhotonView pv) && pv.IsMine)
            PhotonNetwork.Destroy(gameObject);
        else
            Destroy(gameObject);
    }
}