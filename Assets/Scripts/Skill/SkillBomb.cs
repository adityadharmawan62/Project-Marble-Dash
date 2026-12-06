using UnityEngine;
using Photon.Pun;

public class SkillBomb : MonoBehaviour
{
    [Header("Pengaturan Ledakan")]
    [SerializeField] private float knockbackForce = 18f;
    [SerializeField] private float upwardLift = 6f;
    [SerializeField] private float lifeTime = 20f;
    [SerializeField] private float armDelay = 0.4f;

    [Header("Visual Efek")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float explosionDuration = 2f;

    private PlayerMarbleController owner;
    private float spawnTime;
    private bool hasExploded = false;

    public void Initialize(PlayerMarbleController ownerMarble)
    {
        owner = ownerMarble;
        spawnTime = Time.time;
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasExploded) return;
        if (Time.time - spawnTime < armDelay) return;

        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble != owner)
        {
            hasExploded = true;

            Vector3 pushDir = (hitMarble.transform.position - transform.position);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.back;
            pushDir.Normalize();

            Vector3 finalForce = pushDir * knockbackForce + Vector3.up * upwardLift;
            hitMarble.ApplyExternalKnockback(finalForce);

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