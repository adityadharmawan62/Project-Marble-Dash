using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LevelGameManager : MonoBehaviourPunCallbacks
{
    public static LevelGameManager Instance { get; private set; }

    [Header("=== KONFIGURASI SPAWN ===")]
    [Tooltip("Masukkan nama prefab kelereng yang ada di folder Resources (Urutan: Marble 1, Marble 2, Marble 3)")]
    public string[] marblePrefabNames = { "Marble 1", "Marble 2", "Marble 3" };
    [Tooltip("Gambar/Sprite kelereng untuk UI Podium Akhir (Urutan harus sama dengan marblePrefabNames)")]
    public Sprite[] marbleSprites;
    [Tooltip("Prefab AI untuk mode offline (AI1, AI2, dst)")]
    public GameObject aiMarblePrefab;
    [Tooltip("Titik spawn berurutan (minimal 6 titik untuk 6 player)")]
    public Transform[] spawnPoints;
    [Tooltip("Target garis finish untuk navigasi AI")]
    public Transform finishLineTransform;

    [Header("=== UI & SCENE ===")]
    [Tooltip("Teks UI untuk menampilkan waktu berjalan (Format: 0.00)")]
    public TMP_Text raceTimerText;
    [Tooltip("Nama scene Main Menu Anda")]
    public string mainMenuSceneName = "MainMenu";
    [Tooltip("Urutan nama scene level (Contoh: Level1, Level2, Level3)")]
    public string[] levelScenes = { "Level1", "Level2", "Level3" };

    private float elapsedTime = 0f;
    private bool isRaceRunning = false;
    private bool isReturningToMenu = false;

    public float CurrentRaceTime => elapsedTime;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Pastikan GameSessionManager selalu ada
        if (GameSessionManager.Instance == null)
        {
            GameObject sessionObj = new GameObject("GameSessionManager");
            var mgr = sessionObj.AddComponent<GameSessionManager>();
            mgr.levelSceneNames = levelScenes;
        }
        else
        {
            GameSessionManager.Instance.levelSceneNames = levelScenes;
        }

        // Sinkronisasi indeks level berdasarkan nama scene yang sedang aktif
        string activeScene = SceneManager.GetActiveScene().name;
        for (int i = 0; i < levelScenes.Length; i++)
        {
            if (levelScenes[i] == activeScene)
            {
                GameSessionManager.Instance.currentLevelIndex = i;
                break;
            }
        }
    }

    private void Start()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.AutomaticallySyncScene = true;
        }

        SpawnMarbles();
        isRaceRunning = true;
    }

    private void Update()
    {
        if (!isRaceRunning) return;

        elapsedTime += Time.deltaTime;

        if (raceTimerText != null)
        {
            raceTimerText.text = FormatRaceTime(elapsedTime);
        }
    }

    public static string FormatRaceTime(float timeInSeconds)
    {
        return timeInSeconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    public Sprite GetMarbleSprite(int marbleIndex)
    {
        if (marbleSprites == null || marbleSprites.Length == 0) return null;
        int clamped = Mathf.Clamp(marbleIndex, 0, marbleSprites.Length - 1);
        return marbleSprites[clamped];
    }

    // =========================================================
    // PINDAH KE LEVEL BERIKUTNYA (ONLINE & OFFLINE)
    // =========================================================
    public void LoadNextLevel()
    {
        if (GameSessionManager.Instance == null) return;

        string nextScene = GameSessionManager.Instance.GetNextLevelName();
        if (string.IsNullOrEmpty(nextScene)) return;

        GameSessionManager.Instance.AdvanceLevelIndex();
        Time.timeScale = 1f;

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.LoadLevel(nextScene);
            }
        }
        else
        {
            SceneManager.LoadScene(nextScene);
        }
    }

    // =========================================================
    // FUNGSI KEMBALI KE MAIN MENU (ONLINE & OFFLINE)
    // =========================================================
    public void ReturnToMainMenu()
    {
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        Time.timeScale = 1f;

        // Reset data turnamen/level saat kembali ke Main Menu
        if (GameSessionManager.Instance != null)
        {
            GameSessionManager.Instance.ResetSession();
        }

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    public override void OnLeftRoom()
    {
        if (isReturningToMenu)
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void SpawnMarbles()
    {
        bool isAIMode = PlayerPrefs.GetInt(MainMenuManager.PREF_IS_AI_MODE, 0) == 1;

        if (!isAIMode && PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            int spawnIndex = 0;
            Player[] players = PhotonNetwork.PlayerList;

            // Daftarkan semua player di room ke GameSessionManager
            for (int i = 0; i < players.Length; i++)
            {
                string pId = !string.IsNullOrEmpty(players[i].UserId) ? players[i].UserId : players[i].ActorNumber.ToString();
                string pName = string.IsNullOrWhiteSpace(players[i].NickName) ? "Player " + players[i].ActorNumber : players[i].NickName;
                int pMarble = 0;

                if (players[i].CustomProperties.TryGetValue(MainMenuManager.PREF_MARBLE_INDEX, out object val))
                {
                    pMarble = (int)val;
                }

                GameSessionManager.Instance.RegisterOrUpdatePlayer(pId, pName, pMarble, false);

                if (players[i] == PhotonNetwork.LocalPlayer)
                {
                    spawnIndex = i;
                }
            }

            Transform chosenSpawn = spawnPoints[spawnIndex % spawnPoints.Length];

            int localMarbleIndex = 0;
            if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(MainMenuManager.PREF_MARBLE_INDEX, out object localVal))
            {
                localMarbleIndex = (int)localVal;
            }
            else
            {
                localMarbleIndex = PlayerPrefs.GetInt(MainMenuManager.PREF_MARBLE_INDEX, 0);
            }

            localMarbleIndex = Mathf.Clamp(localMarbleIndex, 0, marblePrefabNames.Length - 1);
            string prefabToSpawn = marblePrefabNames[localMarbleIndex];

            PhotonNetwork.Instantiate(prefabToSpawn, chosenSpawn.position, chosenSpawn.rotation);
        }
        else
        {
            // Mode Offline: Player Utama
            int playerMarbleIndex = PlayerPrefs.GetInt(MainMenuManager.PREF_MARBLE_INDEX, 0);
            playerMarbleIndex = Mathf.Clamp(playerMarbleIndex, 0, marblePrefabNames.Length - 1);
            string localName = PlayerPrefs.GetString(MainMenuManager.PREF_PLAYER_NAME, "Player");

            GameSessionManager.Instance.RegisterOrUpdatePlayer("LOCAL_PLAYER", localName, playerMarbleIndex, false);

            GameObject localPrefab = Resources.Load<GameObject>(marblePrefabNames[playerMarbleIndex]);
            if (localPrefab != null && spawnPoints.Length > 0)
            {
                GameObject pObj = Instantiate(localPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
                pObj.name = localName;
            }

            // Mode Offline: AI
            int aiCount = PlayerPrefs.GetInt(MainMenuManager.PREF_AI_COUNT, 1);
            for (int i = 1; i <= aiCount; i++)
            {
                string aiId = "AI_" + i;
                string aiName = "AI" + i;
                GameSessionManager.Instance.RegisterOrUpdatePlayer(aiId, aiName, 0, true);

                if (aiMarblePrefab != null && spawnPoints.Length > 0)
                {
                    Transform aiSpawn = spawnPoints[i % spawnPoints.Length];
                    GameObject aiObj = Instantiate(aiMarblePrefab, aiSpawn.position, aiSpawn.rotation);
                    aiObj.name = aiName;

                    if (aiObj.TryGetComponent(out NPCMarbleController npcCtrl))
                    {
                        npcCtrl.finishLine = finishLineTransform;
                        npcCtrl.InitializeNPC();
                    }
                }
            }
        }
    }
}