using System.Collections;
using UnityEngine;
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class SkillPickup : MonoBehaviourPun
{
    [SerializeField] private float respawnTime = 5f;
    [SerializeField] private float rotateSpeed = 90f;

    private Collider col;
    private MeshRenderer[] renderers;
    private bool isAvailable = true;

    private void Awake()
    {
        col = GetComponent<Collider>();
        renderers = GetComponentsInChildren<MeshRenderer>();
    }

    private void Update()
    {
        if (isAvailable)
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isAvailable) return;

        // Pastikan hanya pemain lokal (yang memiliki kelereng ini) yang memicu pengambilan box
        PhotonView playerPV = other.GetComponentInParent<PhotonView>();
        if (PhotonNetwork.IsConnected && (playerPV == null || !playerPV.IsMine)) return;

        MarbleSkillController skillCtrl = other.GetComponentInParent<MarbleSkillController>();
        if (skillCtrl != null && skillCtrl.TryTriggerSkillBox())
        {
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            {
                photonView.RPC(nameof(RPC_TriggerPickup), RpcTarget.All);
            }
            else
            {
                StartCoroutine(RespawnBoxRoutine());
            }
        }
    }

    [PunRPC]
    private void RPC_TriggerPickup()
    {
        if (!isAvailable) return;
        StartCoroutine(RespawnBoxRoutine());
    }

    private IEnumerator RespawnBoxRoutine()
    {
        isAvailable = false;
        col.enabled = false;
        foreach (var r in renderers) r.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        isAvailable = true;
        col.enabled = true;
        foreach (var r in renderers) r.enabled = true;
    }
}