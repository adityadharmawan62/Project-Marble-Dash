using UnityEngine;
using Photon.Pun;

public class LevelGameManager : MonoBehaviour
{
    [Header("Spawn Settings")]
    [Tooltip("Masukkan prefab Player yang berada di dalam folder Assets/Resources")]
    [SerializeField] private GameObject playerPrefab;
    
    [Tooltip("Titik-titik spawn untuk pemain (Index 0 untuk AI/Host, Index 1-7 untuk Player lain)")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("Mode AI Settings")]
    [Tooltip("Parent yang berisi semua objek NPC/AI di scene (akan otomatis dimatikan saat mode PvP)")]
    [SerializeField] private GameObject npcContainer;

    private void Start()
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            // MODE PVP (ONLINE)
            if (npcContainer != null) npcContainer.SetActive(false);
            SpawnOnlinePlayer();
        }
        else
        {
            // MODE AI (OFFLINE)
            if (npcContainer != null) npcContainer.SetActive(true);
            SpawnOfflinePlayer();
        }
    }

    private void SpawnOnlinePlayer()
    {
        // Tentukan titik spawn berdasarkan urutan masuk room (ActorNumber) agar tidak bertumpuk
        int actorIndex = (PhotonNetwork.LocalPlayer.ActorNumber - 1) % spawnPoints.Length;
        Transform targetSpawn = spawnPoints[actorIndex];

        // Prefab wajib berada di dalam folder "Resources" untuk PhotonNetwork.Instantiate
        PhotonNetwork.Instantiate(playerPrefab.name, targetSpawn.position, targetSpawn.rotation);
    }

    private void SpawnOfflinePlayer()
    {
        Transform targetSpawn = spawnPoints[0];
        GameObject localPlayer = Instantiate(playerPrefab, targetSpawn.position, targetSpawn.rotation);

        // Set nama GameObject dari PlayerPrefs yang diisi di Main Menu
        string savedName = PlayerPrefs.GetString("PlayerName", "Player");
        localPlayer.name = string.IsNullOrWhiteSpace(savedName) ? "Player" : savedName;
    }
}