using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // <-- TAMBAHKAN INI

public class LevelGameManager : MonoBehaviourPunCallbacks
{
    public static LevelGameManager Instance { get; private set; }

    [Header("=== KONFIGURASI SPAWN ===")]
    [Tooltip("Masukkan nama prefab kelereng yang ada di folder Resources (Urutan: Marble 1, Marble 2, Marble 3)")]
    public string[] marblePrefabNames = { "Marble 1", "Marble 2", "Marble 3" };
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
    public string mainMenuSceneName = "MainMenu"; // <-- SESUAIKAN NAMA SCENE DI INSPECTOR

    private float elapsedTime = 0f;
    private bool isRaceRunning = false;
    private bool isReturningToMenu = false;

    public float CurrentRaceTime => elapsedTime;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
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

    // =========================================================
    // FUNGSI KEMBALI KE MAIN MENU (ONLINE & OFFLINE)
    // =========================================================
    public void ReturnToMainMenu()
    {
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        Time.timeScale = 1f; // Pastikan waktu berjalan normal jika sempat di-pause

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            // Keluar dari room terlebih dahulu, pindah scene dilakukan di OnLeftRoom()
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    public override void OnLeftRoom()
    {
        // Dipanggil otomatis setelah berhasil keluar dari Photon Room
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
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] == PhotonNetwork.LocalPlayer)
                {
                    spawnIndex = i;
                    break;
                }
            }

            Transform chosenSpawn = spawnPoints[spawnIndex % spawnPoints.Length];

            int marbleIndex = 0;
            if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(MainMenuManager.PREF_MARBLE_INDEX, out object val))
            {
                marbleIndex = (int)val;
            }
            else
            {
                marbleIndex = PlayerPrefs.GetInt(MainMenuManager.PREF_MARBLE_INDEX, 0);
            }

            marbleIndex = Mathf.Clamp(marbleIndex, 0, marblePrefabNames.Length - 1);
            string prefabToSpawn = marblePrefabNames[marbleIndex];

            PhotonNetwork.Instantiate(prefabToSpawn, chosenSpawn.position, chosenSpawn.rotation);
        }
        else
        {
            int playerMarbleIndex = PlayerPrefs.GetInt(MainMenuManager.PREF_MARBLE_INDEX, 0);
            playerMarbleIndex = Mathf.Clamp(playerMarbleIndex, 0, marblePrefabNames.Length - 1);

            GameObject localPrefab = Resources.Load<GameObject>(marblePrefabNames[playerMarbleIndex]);
            if (localPrefab != null && spawnPoints.Length > 0)
            {
                GameObject pObj = Instantiate(localPrefab, spawnPoints[0].position, spawnPoints[0].rotation);
                pObj.name = PlayerPrefs.GetString(MainMenuManager.PREF_PLAYER_NAME, "Player");
            }

            int aiCount = PlayerPrefs.GetInt(MainMenuManager.PREF_AI_COUNT, 1);
            for (int i = 1; i <= aiCount; i++)
            {
                if (aiMarblePrefab != null && spawnPoints.Length > 0)
                {
                    Transform aiSpawn = spawnPoints[i % spawnPoints.Length];
                    GameObject aiObj = Instantiate(aiMarblePrefab, aiSpawn.position, aiSpawn.rotation);
                    aiObj.name = "AI" + i;

                    if (aiObj.TryGetComponent(out MarbleController ctrl))
                    {
                        ctrl.isPlayer = false;
                        ctrl.finishLine = finishLineTransform;
                    }
                }
            }
        }
    }
}