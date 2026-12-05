using UnityEngine;
using Photon.Pun;

public class SkillBomb : MonoBehaviour
{
    [SerializeField] private float knockbackForce = 18f;
    [SerializeField] private float upwardLift = 6f;
    [SerializeField] private float lifeTime = 20f;
    [SerializeField] private float armDelay = 0.4f; // Jeda singkat agar pemilik tidak langsung meledakkan diri

    private PlayerMarbleController owner;
    private float spawnTime;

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
        if (Time.time - spawnTime < armDelay) return;

        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble != owner)
        {
            Vector3 pushDir = (hitMarble.transform.position - transform.position);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.back;
            pushDir.Normalize();

            Vector3 finalForce = pushDir * knockbackForce + Vector3.up * upwardLift;
            hitMarble.ApplyExternalKnockback(finalForce);

            DestroySelf();
        }
    }

    private void DestroySelf()
    {
        if (PhotonNetwork.IsConnected && TryGetComponent(out PhotonView pv) && pv.IsMine)
            PhotonNetwork.Destroy(gameObject);
        else
            Destroy(gameObject);
    }
}