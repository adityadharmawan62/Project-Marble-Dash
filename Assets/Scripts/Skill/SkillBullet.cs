using UnityEngine;
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class SkillBullet : MonoBehaviourPun
{
    [SerializeField] private float bulletSpeed = 18f;
    [SerializeField] private float lifeTime = 5f;

    private int ownerViewID = -1;
    private Rigidbody rb;
    private Vector3 currentDirection;
    private bool isInitialized = false;
    private Collider ignoredOwnerCollider;

    private void OnDisable()
    {
        CancelInvoke();
        isInitialized = false;

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (TryGetComponent(out TrailRenderer trail))
        {
            trail.Clear();
        }

        // Pulihkan tabrakan fisik jika peluru nanti dipakai oleh player lain
        if (ignoredOwnerCollider != null && TryGetComponent(out Collider myCol))
        {
            Physics.IgnoreCollision(myCol, ignoredOwnerCollider, false);
            ignoredOwnerCollider = null;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
        }
    }

    public void Initialize(PlayerMarbleController ownerMarble, Vector3 direction)
    {
        if (ownerMarble != null && ownerMarble.TryGetComponent(out PhotonView oPV))
        {
            ownerViewID = oPV.ViewID;
        }

        currentDirection = new Vector3(direction.x, 0f, direction.z).normalized;

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            photonView.RPC(nameof(RPC_InitBullet), RpcTarget.AllBuffered, ownerViewID, transform.position, currentDirection);
        }
        else
        {
            SetupBullet(ownerViewID, transform.position, currentDirection);
        }

        if (!PhotonNetwork.IsConnected || photonView.IsMine)
        {
            Invoke(nameof(DestroySelf), lifeTime);
        }
    }

    [PunRPC]
    private void RPC_InitBullet(int ownerID, Vector3 startPos, Vector3 startDir)
    {
        SetupBullet(ownerID, startPos, startDir);
    }

    private void SetupBullet(int ownerID, Vector3 startPos, Vector3 startDir)
    {
        ownerViewID = ownerID;
        transform.position = startPos;
        currentDirection = startDir;
        isInitialized = true;

        // Di client lawan, buat Rigidbody kinematic agar tidak menahan gerakan transform
        if (PhotonNetwork.IsConnected && !photonView.IsMine && rb != null)
        {
            rb.isKinematic = true;
        }

        // Abaikan tabrakan fisik dengan pemilik peluru di semua client
        if (ownerViewID != -1)
        {
            PhotonView ownerPV = PhotonView.Find(ownerViewID);
            if (ownerPV != null && ownerPV.TryGetComponent(out Collider ownerCol) && TryGetComponent(out Collider myCol))
            {
                Physics.IgnoreCollision(myCol, ownerCol, true);
            }
        }
    }

    private void FixedUpdate()
    {
        if (!isInitialized) return;

        // Client lain ikut menggerakkan peluru secara mulus berdasarkan arah terakhir dari pemilik
        if (PhotonNetwork.IsConnected && !photonView.IsMine)
        {
            transform.position += currentDirection * bulletSpeed * Time.fixedDeltaTime;
            return;
        }

        // Pemilik peluru menggerakkan Rigidbody secara fisik
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.sqrMagnitude > 0.01f)
        {
            currentDirection = flatVel.normalized;
        }
        rb.linearVelocity = currentDirection * bulletSpeed;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (PhotonNetwork.IsConnected && !photonView.IsMine) return;

        // Pantulkan arah secara matematis & kirim titik pantul + arah baru ke semua client
        if (collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            normal.y = 0f;
            if (normal.sqrMagnitude > 0.001f)
            {
                currentDirection = Vector3.Reflect(currentDirection, normal.normalized).normalized;
                rb.linearVelocity = currentDirection * bulletSpeed;

                if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
                {
                    photonView.RPC(nameof(RPC_SyncBounce), RpcTarget.Others, transform.position, currentDirection);
                }
            }
        }

        // Jika mengenai player lain -> paksa pemilik kelereng korban untuk Respawn
        PlayerMarbleController hitMarble = collision.gameObject.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble.TryGetComponent(out PhotonView hitPV))
        {
            if (hitPV.ViewID != ownerViewID)
            {
                if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
                {
                    hitPV.RPC(nameof(PlayerMarbleController.RPC_Respawn), hitPV.Owner);
                }
                else
                {
                    hitMarble.Respawn();
                }
            }
        }
    }

    [PunRPC]
    private void RPC_SyncBounce(Vector3 bouncePos, Vector3 newDir)
    {
        transform.position = bouncePos;
        currentDirection = newDir;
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