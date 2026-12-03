using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // <-- TAMBAHKAN INI
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class FinishSystem : MonoBehaviourPun
{
    [Header("=== UI REFERENCES ===")]
    [SerializeField] private GameObject winLosePanel;      // Panel UI utama yang muncul saat player lokal finish
    [SerializeField] private Transform rankContent;        // Transform parent dengan Vertical Layout Group
    [SerializeField] private GameObject playerStatsPrefab; // Prefab yang memiliki komponen PlayerStatsItem
    [SerializeField] private Button mainMenuButton;        // <-- TOMBOL KEMBALI KE MAIN MENU

    private int currentRank = 1;
    private HashSet<string> finishedIdentifiers = new HashSet<string>();

    private void Start()
    {
        if (winLosePanel != null)
        {
            winLosePanel.SetActive(false);
        }

        // Daftarkan listener tombol secara otomatis
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(OnMainMenuButtonClicked);
        }
    }

    private void OnMainMenuButtonClicked()
    {
        // Nonaktifkan tombol agar tidak diklik berkali-kali saat proses LeaveRoom
        if (mainMenuButton != null)
        {
            mainMenuButton.interactable = false;
        }

        if (LevelGameManager.Instance != null)
        {
            LevelGameManager.Instance.ReturnToMainMenu();
        }
        else
        {
            // Fallback jika LevelGameManager tidak ditemukan
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
                PhotonNetwork.LeaveRoom();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        MarbleController marble = other.GetComponent<MarbleController>();
        if (marble == null) return;

        // Mode Online (Photon PvP)
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            PhotonView targetView = other.GetComponent<PhotonView>();
            if (targetView != null && targetView.IsMine)
            {
                string playerId = targetView.Owner.UserId ?? targetView.Owner.ActorNumber.ToString();
                if (finishedIdentifiers.Contains(playerId)) return;

                string playerName = string.IsNullOrWhiteSpace(targetView.Owner.NickName) ? "Player" : targetView.Owner.NickName;
                float finishTime = LevelGameManager.Instance != null ? LevelGameManager.Instance.CurrentRaceTime : Time.timeSinceLevelLoad;

                photonView.RPC(nameof(RPC_RecordPlayerFinish), RpcTarget.AllBuffered, playerId, playerName, finishTime);

                ShowLocalWinLosePanel();
            }
        }
        else
        {
            // Mode Offline (AI)
            string objId = other.gameObject.GetInstanceID().ToString();
            if (finishedIdentifiers.Contains(objId)) return;

            float finishTime = LevelGameManager.Instance != null ? LevelGameManager.Instance.CurrentRaceTime : Time.timeSinceLevelLoad;
            RecordFinishLocal(objId, other.gameObject.name, finishTime);

            if (marble.IsLocalControlled)
            {
                ShowLocalWinLosePanel();
            }
        }
    }

    [PunRPC]
    private void RPC_RecordPlayerFinish(string playerId, string playerName, float finishTime)
    {
        RecordFinishLocal(playerId, playerName, finishTime);
    }

    private void RecordFinishLocal(string uniqueId, string playerName, float finishTime)
    {
        if (finishedIdentifiers.Contains(uniqueId)) return;

        finishedIdentifiers.Add(uniqueId);
        SpawnStatUI(currentRank, playerName, finishTime);
        currentRank++;
    }

    private void SpawnStatUI(int rank, string playerName, float finishTime)
    {
        if (playerStatsPrefab == null || rankContent == null) return;

        GameObject newStat = Instantiate(playerStatsPrefab, rankContent);
        if (newStat.TryGetComponent(out PlayerStatsItem statItem))
        {
            statItem.SetupStats(rank, playerName, finishTime);
        }
        else
        {
            Debug.LogWarning("Komponen PlayerStatsItem tidak ditemukan pada PlayerStatsPrefab!");
        }
    }

    private void ShowLocalWinLosePanel()
    {
        if (winLosePanel != null)
        {
            winLosePanel.SetActive(true);
        }

        if (Camera.main != null && Camera.main.TryGetComponent(out CameraController camCtrl))
        {
            camCtrl.UnlockCursor();
        }
    }
}