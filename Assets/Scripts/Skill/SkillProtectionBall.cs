using UnityEngine;
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class SkillProtectionBall : MonoBehaviourPun
{
    [SerializeField] private float orbitRadius = 1.6f;
    [SerializeField] private float orbitSpeed = 240f; // Derajat per detik
    [SerializeField] private float knockbackForce = 16f;
    [SerializeField] private float upwardLift = 4f;

    private PlayerMarbleController owner;
    private int ownerViewID = -1;
    private float currentAngle;
    private bool isInitialized = false;

    private void OnEnable()
    {
        currentAngle = 0f;
        isInitialized = false;
    }

    private void OnDisable()
    {
        CancelInvoke();
        isInitialized = false;

        // Cabut status kebal saat objek dikembalikan ke pool
        if (owner != null)
        {
            owner.IsProtected = false;
            owner = null;
        }
    }

    public void Initialize(PlayerMarbleController ownerMarble, float duration)
    {
        if (ownerMarble != null && ownerMarble.TryGetComponent(out PhotonView oPV))
        {
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            {
                // Kirim ID pemilik & durasi ke semua client (termasuk late-joiner)
                photonView.RPC(nameof(RPC_InitProtection), RpcTarget.AllBuffered, oPV.ViewID, duration);
            }
            else
            {
                SetupProtection(ownerMarble, oPV.ViewID, duration);
            }
        }
    }

    [PunRPC]
    private void RPC_InitProtection(int ownerID, float duration)
    {
        PhotonView targetPV = PhotonView.Find(ownerID);
        PlayerMarbleController foundOwner = targetPV != null ? targetPV.GetComponent<PlayerMarbleController>() : null;
        SetupProtection(foundOwner, ownerID, duration);
    }

    private void SetupProtection(PlayerMarbleController ownerMarble, int ownerID, float duration)
    {
        owner = ownerMarble;
        ownerViewID = ownerID;
        isInitialized = true;

        if (owner != null)
        {
            owner.IsProtected = true;

            // Putar SFX protection hanya untuk local player yang mendapatkan skill ini
            if (owner.IsLocalControlled && AudioManager.instance != null)
            {
                AudioManager.instance.PlaySound(SoundType.sfxProtection);
            }
        }

        // Hanya pemilik skill yang berhak menghancurkan objek jaringan setelah durasi habis
        if (!PhotonNetwork.IsConnected || photonView.IsMine)
        {
            Invoke(nameof(DestroySelf), duration);
        }
    }

    private void Update()
    {
        if (!isInitialized) return;

        if (owner == null)
        {
            if (!PhotonNetwork.IsConnected || photonView.IsMine)
            {
                DestroySelf();
            }
            return;
        }

        // Hitung posisi orbit di semua client agar gerakan mulus tanpa patah-patah
        currentAngle += orbitSpeed * Time.deltaTime;
        float rad = currentAngle * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * orbitRadius;
        transform.position = owner.transform.position + offset;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Hanya pemilik perisai yang menghitung tabrakan agar tidak terjadi knockback ganda
        if (PhotonNetwork.IsConnected && !photonView.IsMine) return;
        if (owner == null) return;

        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble != owner)
        {
            Vector3 pushDir = (hitMarble.transform.position - owner.transform.position);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.forward;
            pushDir.Normalize();

            Vector3 finalForce = pushDir * knockbackForce + Vector3.up * upwardLift;

            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && hitMarble.TryGetComponent(out PhotonView hitPV))
            {
                if (hitPV.ViewID != ownerViewID)
                {
                    hitPV.RPC(nameof(PlayerMarbleController.RPC_ApplyExternalKnockback), hitPV.Owner, finalForce);
                }
            }
            else
            {
                hitMarble.ApplyExternalKnockback(finalForce);
            }
        }
    }

    private void OnDestroy()
    {
        // Pastikan status kebal dicabut di semua client saat bola pelindung hancur
        if (owner != null)
        {
            owner.IsProtected = false;
        }
    }

    private void DestroySelf()
    {
        CancelInvoke();
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            if (photonView.IsMine)
            {
                PhotonNetwork.Destroy(gameObject);
            }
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