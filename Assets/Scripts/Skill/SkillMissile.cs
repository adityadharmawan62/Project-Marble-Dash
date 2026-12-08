using UnityEngine;
using System.Collections;
using Photon.Pun;

[RequireComponent(typeof(PhotonView), typeof(PhotonTransformView), typeof(Rigidbody))]
public class SkillMissile : MonoBehaviourPun
{
    [Header("Pengaturan Misil")]
    [SerializeField] private float speed = 22f;
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float hoverHeightOffset = 0.4f; // Agar misil tidak menyerempet tanah
    [SerializeField] private float knockbackForce = 20f;
    [SerializeField] private float upwardLift = 7f;
    [SerializeField] private float maxLifeTime = 8f;

    [Header("Visual Efek")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float explosionDuration = 2f;

    private int ownerViewID = -1;
    private Transform targetTransform;
    private PlayerMarbleController targetMarble;
    private Rigidbody rb;
    private bool hasExploded = false;

    // Mengecek apakah misil dikontrol oleh perangkat ini (support Online & Offline)
    private bool IsLocallyControlled => !PhotonNetwork.IsConnected || !PhotonNetwork.InRoom || photonView.IsMine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false; // Pastikan gravitasi mati otomatis
    }

    private void OnEnable()
    {
        hasExploded = false;
        targetTransform = null;
        targetMarble = null;
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void OnDisable()
    {
        CancelInvoke();
    }

    public void Initialize(PlayerMarbleController ownerMarble, PlayerMarbleController leadingEnemy)
    {
        int ownerID = (ownerMarble != null && ownerMarble.TryGetComponent(out PhotonView oPV)) ? oPV.ViewID : -1;
        int targetID = (leadingEnemy != null && leadingEnemy.TryGetComponent(out PhotonView tPV)) ? tPV.ViewID : -1;

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            photonView.RPC(nameof(RPC_InitMissile), RpcTarget.AllBuffered, ownerID, targetID);
        }
        else
        {
            // Fallback untuk mode offline
            ownerViewID = ownerID;
            if (leadingEnemy != null && !leadingEnemy.HasFinished)
            {
                targetMarble = leadingEnemy;
                targetTransform = leadingEnemy.transform;
            }
        }

        if (IsLocallyControlled)
        {
            Invoke(nameof(DestroySelf), maxLifeTime);
        }
    }

    [PunRPC]
    private void RPC_InitMissile(int ownerID, int targetID)
    {
        ownerViewID = ownerID;
        if (targetID != -1)
        {
            PhotonView targetPV = PhotonView.Find(targetID);
            if (targetPV != null)
            {
                targetMarble = targetPV.GetComponent<PlayerMarbleController>();
                if (targetMarble == null || !targetMarble.HasFinished)
                {
                    targetTransform = targetPV.transform;
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (!IsLocallyControlled || hasExploded) return;

        // Lepas kunci target jika pemain tersebut baru saja melewati garis finish saat misil terbang
        if (targetMarble != null && targetMarble.HasFinished)
        {
            targetMarble = null;
            targetTransform = null;
        }

        if (targetTransform != null)
        {
            // Arahkan sedikit ke atas titik pusat target agar tidak menyentuh lantai lintasan
            Vector3 targetPos = targetTransform.position + Vector3.up * hoverHeightOffset;
            Vector3 dirToTarget = (targetPos - transform.position).normalized;

            Vector3 newDir = Vector3.RotateTowards(transform.forward, dirToTarget, turnSpeed * Time.fixedDeltaTime, 0f);
            rb.MoveRotation(Quaternion.LookRotation(newDir));
        }

        rb.linearVelocity = transform.forward * speed;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsLocallyControlled || hasExploded) return;
        if (other.isTrigger) return;

        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null)
        {
            // Cek agar tidak meledak mengenai diri sendiri
            if (hitMarble.TryGetComponent(out PhotonView hitPV) && hitPV.ViewID == ownerViewID) return;

            hasExploded = true;
            Vector3 pushDir = (hitMarble.transform.position - transform.position).normalized;
            pushDir.y = 0f;
            Vector3 finalForce = pushDir * knockbackForce + Vector3.up * upwardLift;

            TriggerExplosionNetworkOrLocal(transform.position);

            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && hitMarble.photonView != null)
            {
                hitMarble.photonView.RPC("RPC_ApplyExternalKnockback", hitMarble.photonView.Owner, finalForce);
            }

            DestroySelf();
        }
        // Meledak jika menabrak tembok/rintangan, tapi abaikan layer "Ground"
        else if (other.gameObject.layer != LayerMask.NameToLayer("Ground"))
        {
            hasExploded = true;
            TriggerExplosionNetworkOrLocal(transform.position);
            DestroySelf();
        }
    }

    private void TriggerExplosionNetworkOrLocal(Vector3 pos)
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            photonView.RPC(nameof(RPC_Explode), RpcTarget.All, pos);
        }
        else
        {
            RPC_Explode(pos);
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