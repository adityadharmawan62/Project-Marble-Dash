using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;

[System.Serializable]
public class RankImageDatabase
{
    public Sprite rank1Sprite;      // Gambar untuk Juara 1
    public Sprite rank2Sprite;      // Gambar untuk Juara 2
    public Sprite rank3Sprite;      // Gambar untuk Juara 3
    public Sprite otherRankSprite;  // Gambar untuk Peringkat 4 ke atas (selain 3 besar)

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

    [Header("=== UI PANEL LEVEL BIASA (LEVEL 1 & 2) ===")]
    [SerializeField] private GameObject winLosePanel;      // Panel hasil per level
    [SerializeField] private Transform rankContent;        // Transform parent dengan Vertical Layout Group
    [SerializeField] private GameObject playerStatsPrefab; // Prefab dengan komponen PlayerStatsItem
    [SerializeField] private Button mainMenuButton;        // Tombol kembali ke Main Menu di panel level
    [SerializeField] private Button nextLevelButton;       // Tombol lanjut ke Level berikutnya

    [Header("=== UI PANEL AKHIR TURNAMEN (LEVEL 3) ===")]
    [SerializeField] private GameObject winLosePanelGame;  // Panel Podium Akhir di Level 3
    [SerializeField] private Button MainMenuBtn;           // Tombol Main Menu di dalam winLosePanelGame
    [SerializeField] private GameObject winnerImgPrefab;   // Prefab piala/mahkota untuk podium akhir

    [Header("=== PODIUM RANK 1 - 3 ===")]
    [SerializeField] private Transform WinnerContentRank1;
    [SerializeField] private Transform WinnerContentRank2;
    [SerializeField] private Transform WinnerContentRank3;

    [SerializeField] private TMP_Text PlayerName1Text;
    [SerializeField] private TMP_Text PlayerName2Text;
    [SerializeField] private TMP_Text PlayerName3Text;

    [SerializeField] private Image MarblePlayer1Img;
    [SerializeField] private Image MarblePlayer2Img;
    [SerializeField] private Image MarblePlayer3Img;

    private int currentRank = 1;
    private HashSet<string> finishedIdentifiers = new HashSet<string>();

    private void Start()
    {
        if (winLosePanel != null) winLosePanel.SetActive(false);
        if (winLosePanelGame != null) winLosePanelGame.SetActive(false);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(() => TriggerReturnToMenu(mainMenuButton));
        }

        if (MainMenuBtn != null)
        {
            MainMenuBtn.onClick.RemoveAllListeners();
            MainMenuBtn.onClick.AddListener(() => TriggerReturnToMenu(MainMenuBtn));
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveAllListeners();
            nextLevelButton.onClick.AddListener(OnNextLevelButtonClicked);
        }
    }

    private void TriggerReturnToMenu(Button clickedBtn)
    {
        if (clickedBtn != null) clickedBtn.interactable = false;

        if (LevelGameManager.Instance != null)
        {
            LevelGameManager.Instance.ReturnToMainMenu();
        }
        else
        {
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
                PhotonNetwork.LeaveRoom();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }

    private void OnNextLevelButtonClicked()
    {
        if (nextLevelButton != null) nextLevelButton.interactable = false;

        if (LevelGameManager.Instance != null)
        {
            LevelGameManager.Instance.LoadNextLevel();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        MarbleBase marble = other.GetComponent<MarbleBase>();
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

        // Jika juara 1 di level ini, tambahkan poin kemenangan ke GameSessionManager
        if (currentRank == 1 && GameSessionManager.Instance != null)
        {
            GameSessionManager.Instance.AddFirstPlaceWin(uniqueId);
        }

        int totalWins = GameSessionManager.Instance != null ? GameSessionManager.Instance.GetPlayerWins(uniqueId) : (currentRank == 1 ? 1 : 0);

        SpawnStatUI(currentRank, playerName, finishTime, totalWins);
        currentRank++;

        // Jika di Level 3 (Final Level) dan podium sudah tampil, perbarui data podium secara real-time saat pemain lain menyusul finish
        if (winLosePanelGame != null && winLosePanelGame.activeSelf)
        {
            PopulateFinalPodium();
        }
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

        bool isFinalLevel = GameSessionManager.Instance != null && GameSessionManager.Instance.IsFinalLevel;

        if (isFinalLevel && winLosePanelGame != null)
        {
            // Aktifkan Panel Akhir Turnamen di Level 3
            if (winLosePanel != null) winLosePanel.SetActive(false);
            winLosePanelGame.SetActive(true);
            PopulateFinalPodium();
        }
        else
        {
            // Aktifkan Panel Level Biasa (Level 1 / Level 2)
            if (winLosePanel != null) winLosePanel.SetActive(true);

            if (nextLevelButton != null)
            {
                bool hasNext = GameSessionManager.Instance != null && !GameSessionManager.Instance.IsFinalLevel;
                nextLevelButton.gameObject.SetActive(hasNext);

                // Di mode online, hanya Host (MasterClient) yang bisa menekan tombol Next Level
                if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
                {
                    nextLevelButton.interactable = PhotonNetwork.IsMasterClient;
                }
                else
                {
                    nextLevelButton.interactable = true;
                }
            }
        }
    }

    private void PopulateFinalPodium()
    {
        if (GameSessionManager.Instance == null) return;

        List<PlayerSessionData> standings = GameSessionManager.Instance.GetSortedStandings();

        // Slot Peringkat 1
        SetupPodiumSlot(
            standings.Count > 0 ? standings[0] : null,
            PlayerName1Text,
            MarblePlayer1Img,
            WinnerContentRank1
        );

        // Slot Peringkat 2
        SetupPodiumSlot(
            standings.Count > 1 ? standings[1] : null,
            PlayerName2Text,
            MarblePlayer2Img,
            WinnerContentRank2
        );

        // Slot Peringkat 3
        SetupPodiumSlot(
            standings.Count > 2 ? standings[2] : null,
            PlayerName3Text,
            MarblePlayer3Img,
            WinnerContentRank3
        );
    }

    private void SetupPodiumSlot(PlayerSessionData data, TMP_Text nameText, Image marbleImg, Transform winnerContainer)
    {
        if (winnerContainer != null)
        {
            foreach (Transform child in winnerContainer)
            {
                Destroy(child.gameObject);
            }
        }

        if (data == null)
        {
            if (nameText != null) nameText.text = "-";
            if (marbleImg != null) marbleImg.gameObject.SetActive(false);
            return;
        }

        if (nameText != null)
        {
            nameText.text = data.playerName;
        }

        if (marbleImg != null)
        {
            marbleImg.gameObject.SetActive(true);
            if (LevelGameManager.Instance != null)
            {
                Sprite sp = LevelGameManager.Instance.GetMarbleSprite(data.marbleIndex);
                if (sp != null) marbleImg.sprite = sp;
            }
        }

        // Spawn WinnerImgPrefab sebanyak jumlah juara 1 yang diraih pemain ini
        if (winnerContainer != null && winnerImgPrefab != null && data.wins > 0)
        {
            for (int i = 0; i < data.wins; i++)
            {
                Instantiate(winnerImgPrefab, winnerContainer);
            }
        }
    }
}