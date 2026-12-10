using UnityEngine;
using TMPro;
using Photon.Pun;

public class MarbleNameDisplay : MonoBehaviourPun
{
    [Header("Referensi TMP Text di dalam Prefab Marble")]
    public TMP_Text usernameText;

    [Header("Opsional: Agar teks selalu menghadap kamera")]
    public bool faceCamera = true;
    private Transform mainCamTransform;

    private void Start()
    {
        // Cari komponen TMP_Text secara otomatis jika belum di-assign di Inspector
        if (usernameText == null)
        {
            usernameText = GetComponentInChildren<TMP_Text>();
        }

        // Ambil nama pemilik marble dari PhotonNetwork
        if (usernameText != null && photonView != null && photonView.Owner != null)
        {
            string ownerName = photonView.Owner.NickName;
            usernameText.text = string.IsNullOrWhiteSpace(ownerName) ? "Player" : ownerName;
        }

        if (Camera.main != null)
        {
            mainCamTransform = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        // Membuat teks nama melayang selalu menghadap kamera (Billboard)
        if (faceCamera && usernameText != null && mainCamTransform != null)
        {
            usernameText.transform.rotation = mainCamTransform.rotation;
        }
    }
}