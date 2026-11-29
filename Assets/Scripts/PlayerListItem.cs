using UnityEngine;
using TMPro;

public class PlayerListItem : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private GameObject indicatorPlayer;

    public void Setup(string playerName, bool isLocalPlayer)
    {
        // Pastikan jika nama kosong tetap menampilkan "Player"
        playerNameText.text = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName;

        // Aktifkan indikator hanya jika ini adalah pemain lokal (Anda)
        indicatorPlayer.SetActive(isLocalPlayer);
    }
}