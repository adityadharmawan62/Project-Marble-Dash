using UnityEngine;
using System.Collections;
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class SkillBomb : MonoBehaviourPun
{
    [Header("Pengaturan Ledakan")]
    [SerializeField] private float knockbackForce = 18f;
    [SerializeField] private float upwardLift = 6f;
    [SerializeField] private float lifeTime = 20f;
    [SerializeField] private float armDelay = 0.4f;

    [Header("Visual Efek")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float explosionDuration = 2f;

    private int ownerViewID = -1;
    private float spawnTime;
    private bool hasExploded = false;

    private void OnEnable()
    {
        hasExploded = false;
        spawnTime = Time.time;
    }

    private void OnDisable()
    {
        CancelInvoke();
    }

    public void Initialize(PlayerMarbleController ownerMarble)
    {
        spawnTime = Time.time;
        if (ownerMarble != null && ownerMarble.TryGetComponent(out PhotonView ownerPV))
        {
            // Kirim ID pemilik ke semua client agar bom tahu siapa pemiliknya
            photonView.RPC(nameof(RPC_InitBomb), RpcTarget.AllBuffered, ownerPV.ViewID);
        }
    }

    [PunRPC]
    private void RPC_InitBomb(int ownerID)
    {
        ownerViewID = ownerID;
        spawnTime = Time.time;
    }

    private void Start()
    {
        // Hanya pemilik bom yang berhak menghancurkannya di jaringan setelah lifeTime habis
        if (photonView.IsMine)
        {
            Invoke(nameof(DestroySelf), lifeTime);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Hanya pemilik bom yang mengecek tabrakan agar tidak terjadi ledakan ganda
        if (!photonView.IsMine) return;
        if (hasExploded) return;
        if (Time.time - spawnTime < armDelay) return;

        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble.TryGetComponent(out PhotonView hitPV))
        {
            if (hitPV.ViewID == ownerViewID) return; // Abaikan pemilik bom

            hasExploded = true;

            Vector3 pushDir = (hitMarble.transform.position - transform.position);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.back;
            pushDir.Normalize();

            Vector3 finalForce = pushDir * knockbackForce + Vector3.up * upwardLift;

            // Kirim efek ledakan ke semua pemain & knockback ke pemilik kelereng korban
            photonView.RPC(nameof(RPC_Explode), RpcTarget.All, transform.position);
            hitPV.RPC("RPC_ApplyExternalKnockback", hitPV.Owner, finalForce);

            DestroySelf();
        }
    }

    [PunRPC]
    private void RPC_Explode(Vector3 explodePos)
    {
        hasExploded = true;

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySound(SoundType.sfxExplosion);
        }

        if (explosionPrefab != null)
        {
            if (SkillPoolManager.Instance != null)
            {
                SkillPoolManager.Instance.SpawnLocalTimed(explosionPrefab, explodePos, Quaternion.identity, explosionDuration);
            }
            else
            {
                GameObject vfx = Instantiate(explosionPrefab, explodePos, Quaternion.identity);
                Destroy(vfx, explosionDuration);
            }
        }
    }
    
    private void DestroySelf()
    {
        CancelInvoke();
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            if (photonView.IsMine) PhotonNetwork.Destroy(gameObject);
        }
        else if (SkillPoolManager.Instance != null)
        {
            SkillPoolManager.Instance.DespawnLocal(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}