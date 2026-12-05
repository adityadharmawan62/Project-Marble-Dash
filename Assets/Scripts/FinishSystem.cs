using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

[System.Serializable]
public class RankImageDatabase
{
    public Sprite rank1Sprite;      // Gambar untuk Juara 1
    public Sprite rank2Sprite;      // Gambar untuk Juara 2
    public Sprite rank3Sprite;      // Gambar untuk Juara 3
    public Sprite otherRankSprite;  // Gambar untuk Peringkat 4 ke atas

    public Sprite GetSpriteByRank(int rank)
    {
        switch (rank)
        {
            case 1: return rank1Sprite;
            case 2: return rank2Sprite;
            case 3: return rank3Sprite;
            default: return otherRankSprite;
        }
    }
}

[RequireComponent(typeof(PhotonView))]
public class FinishSystem : MonoBehaviourPun
{
    [Header("=== DATABASE GAMBAR PERINGKAT ===")]
    [SerializeField] private RankImageDatabase rankImageDatabase;

    [Header("=== UI PANEL HASIL BALAPAN ===")]
    [SerializeField] private GameObject winLosePanel;      // Panel hasil balapan
    [SerializeField] private Transform rankContent;        // Transform parent dengan Vertical Layout Group
    [SerializeField] private GameObject playerStatsPrefab; // Prefab dengan komponen PlayerStatsItem
    [SerializeField] private Button mainMenuButton;        // Tombol kembali ke Main Menu

    private int currentRank = 1;
    private HashSet<string> finishedIdentifiers = new HashSet<string>();

    private void Start()
    {
        if (winLosePanel != null) winLosePanel.SetActive(false);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(TriggerReturnToMenu);

            // Di mode online, hanya Host (MasterClient) yang dapat mengembalikan room ke Main Menu
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            {
                mainMenuButton.interactable = PhotonNetwork.IsMasterClient;
            }
        }
    }

    private void TriggerReturnToMenu()
    {
        if (mainMenuButton != null) mainMenuButton.interactable = false;

        if (LevelGameManager.Instance != null)
        {
            LevelGameManager.Instance.ReturnToMainMenu();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerMarbleController marble = other.GetComponent<PlayerMarbleController>();
        if (marble == null) return;

        // Mode Online (Photon PvP)
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            PhotonView targetView = other.GetComponent<PhotonView>();
            if (targetView != null && targetView.IsMine)
            {
                string playerId = !string.IsNullOrEmpty(targetView.Owner.UserId)
                    ? targetView.Owner.UserId
                    : targetView.Owner.ActorNumber.ToString();

                if (finishedIdentifiers.Contains(playerId)) return;

                string playerName = string.IsNullOrWhiteSpace(targetView.Owner.NickName)
                    ? "Player " + targetView.Owner.ActorNumber
                    : targetView.Owner.NickName;

                float finishTime = LevelGameManager.Instance != null ? LevelGameManager.Instance.CurrentRaceTime : Time.timeSinceLevelLoad;

                photonView.RPC(nameof(RPC_RecordPlayerFinish), RpcTarget.AllBuffered, playerId, playerName, finishTime);

                HandleLocalPanelDisplay();
            }
        }
        else
        {
            // Mode Offline (Player vs AI)
            bool isPlayer = marble is PlayerMarbleController;
            string participantId = isPlayer ? "LOCAL_PLAYER" : other.gameObject.name.Replace("AI", "AI_");
            if (finishedIdentifiers.Contains(participantId)) return;

            float finishTime = LevelGameManager.Instance != null ? LevelGameManager.Instance.CurrentRaceTime : Time.timeSinceLevelLoad;
            RecordFinishLocal(participantId, other.gameObject.name, finishTime);

            if (marble is PlayerMarbleController player && player.IsLocalControlled)
            {
                HandleLocalPanelDisplay();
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

        int isWinner = (currentRank == 1) ? 1 : 0;
        SpawnStatUI(currentRank, playerName, finishTime, isWinner);
        currentRank++;
    }

    private void SpawnStatUI(int rank, string playerName, float finishTime, int totalWins)
    {
        if (playerStatsPrefab == null || rankContent == null) return;

        GameObject newStat = Instantiate(playerStatsPrefab, rankContent);
        if (newStat.TryGetComponent(out PlayerStatsItem statItem))
        {
            Sprite rankSprite = rankImageDatabase != null ? rankImageDatabase.GetSpriteByRank(rank) : null;
            statItem.SetupStats(rank, playerName, finishTime, totalWins, rankSprite);
        }
    }

    private void HandleLocalPanelDisplay()
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraController camCtrl))
        {
            camCtrl.UnlockCursor();
        }

        if (winLosePanel != null)
        {
            winLosePanel.SetActive(true);
        }
    }
}