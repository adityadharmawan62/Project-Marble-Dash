using UnityEngine;
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class SkillBullet : MonoBehaviourPun, IPunInstantiateMagicCallback
{
    [SerializeField] private float bulletSpeed = 18f;
    [SerializeField] private float lifeTime = 5f;

    private int ownerViewID = -1;
    private Rigidbody rb;
    private Collider myCollider;
    private Collider ignoredOwnerCollider;
    private Vector3 currentDirection;
    private bool isInitialized = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        myCollider = GetComponent<Collider>();

        if (rb != null)
        {
            rb.useGravity = false;
        }
    }

    private void OnDisable()
    {
        CancelInvoke();
        isInitialized = false;

        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            // WAJIB: Reset isKinematic agar aman saat dipakai ulang dari Object Pool
            rb.isKinematic = false;
        }

        if (TryGetComponent(out TrailRenderer trail))
        {
            trail.Clear();
        }

        // Pulihkan tabrakan fisik dengan pemilik sebelumnya saat kembali ke Pool
        if (ignoredOwnerCollider != null && myCollider != null)
        {
            Physics.IgnoreCollision(myCollider, ignoredOwnerCollider, false);
            ignoredOwnerCollider = null;
        }
    }

    // Dipanggil untuk mode Offline / Lokal
    public void Initialize(PlayerMarbleController ownerMarble, Vector3 direction)
    {
        int id = -1;
        if (ownerMarble != null && ownerMarble.TryGetComponent(out PhotonView oPV))
        {
            id = oPV.ViewID;
        }

        Vector3 flatDir = new Vector3(direction.x, 0f, direction.z).normalized;
        SetupBullet(id, transform.position, flatDir);

        if (!PhotonNetwork.IsConnected || photonView.IsMine)
        {
            CancelInvoke(nameof(DestroySelf));
            Invoke(nameof(DestroySelf), lifeTime);
        }
    }

    // Otomatis dipanggil oleh Photon di SEMUA client tepat saat PhotonNetwork.Instantiate berjalan
    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        object[] data = info.photonView.InstantiationData;
        if (data != null && data.Length >= 2)
        {
            int id = (int)data[0];
            Vector3 dir = (Vector3)data[1];
            SetupBullet(id, transform.position, dir);
        }

        if (photonView.IsMine)
        {
            CancelInvoke(nameof(DestroySelf));
            Invoke(nameof(DestroySelf), lifeTime);
        }
    }

    private void SetupBullet(int ownerID, Vector3 startPos, Vector3 startDir)
    {
        ownerViewID = ownerID;
        transform.position = startPos;
        currentDirection = startDir.sqrMagnitude > 0.001f ? startDir.normalized : transform.forward;

        // Pastikan status isKinematic sesuai dengan kepemilikan saat ini
        bool isRemote = PhotonNetwork.IsConnected && !photonView.IsMine;
        if (rb != null)
        {
            rb.isKinematic = isRemote;
            if (!isRemote)
            {
                rb.linearVelocity = currentDirection * bulletSpeed;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // Abaikan tabrakan fisik dengan pemilik peluru & simpan referensinya untuk OnDisable
        if (ownerViewID != -1 && myCollider != null)
        {
            PhotonView ownerPV = PhotonView.Find(ownerViewID);
            if (ownerPV != null && ownerPV.TryGetComponent(out Collider ownerCol))
            {
                ignoredOwnerCollider = ownerCol;
                Physics.IgnoreCollision(myCollider, ignoredOwnerCollider, true);
            }
        }

        isInitialized = true;
    }

    private void FixedUpdate()
    {
        if (!isInitialized) return;

        // Client lain menggerakkan peluru secara mulus berdasarkan arah terakhir
        if (PhotonNetwork.IsConnected && !photonView.IsMine)
        {
            transform.position += currentDirection * bulletSpeed * Time.fixedDeltaTime;
            return;
        }

        // Pemilik peluru menggerakkan Rigidbody secara fisik
        if (rb != null && !rb.isKinematic)
        {
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (flatVel.sqrMagnitude > 0.01f)
            {
                currentDirection = flatVel.normalized;
            }
            rb.linearVelocity = currentDirection * bulletSpeed;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (PhotonNetwork.IsConnected && !photonView.IsMine) return;

        if (collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            normal.y = 0f;
            if (normal.sqrMagnitude > 0.001f)
            {
                currentDirection = Vector3.Reflect(currentDirection, normal.normalized).normalized;
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = currentDirection * bulletSpeed;
                }

                if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
                {
                    photonView.RPC(nameof(RPC_SyncBounce), RpcTarget.Others, transform.position, currentDirection);
                }
            }
        }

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