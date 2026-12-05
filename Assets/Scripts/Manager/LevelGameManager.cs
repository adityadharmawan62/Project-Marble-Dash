using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class LevelGameManager : MonoBehaviourPunCallbacks
{
    public static LevelGameManager Instance { get; private set; }

    [Header("=== KONFIGURASI SPAWN ===")]
    [Tooltip("Masukkan nama prefab kelereng yang ada di folder Resources (Urutan: Marble 1, Marble 2, Marble 3)")]
    public string[] marblePrefabNames = { "Marble 1", "Marble 2", "Marble 3" };
    [Tooltip("Gambar/Sprite kelereng (Urutan harus sama dengan marblePrefabNames)")]
    public Sprite[] marbleSprites;
    [Tooltip("Titik spawn berurutan (minimal 6 titik untuk 6 player)")]
    public Transform[] spawnPoints;

    [Header("=== UI & SCENE ===")]
    [Tooltip("Teks UI untuk menampilkan waktu berjalan (Format: 0.00)")]
    public TMP_Text raceTimerText;
    [Tooltip("Nama scene Main Menu Anda")]
    public string mainMenuSceneName = "MainMenu";

    [Header("=== UI EXIT PANEL ===")]
    public GameObject exitPanel;
    public Button exitYesBtn;
    public Button exitNoBtn;

    private float elapsedTime = 0f;
    private bool isRaceRunning = false;
    private bool isReturningToMenu = false;
    private bool isPaused = false;

    public float CurrentRaceTime => elapsedTime;
    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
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
        if (!isRaceRunning || isPaused) return;

        elapsedTime += Time.deltaTime;

        if (raceTimerText != null)
        {
            raceTimerText.text = FormatRaceTime(elapsedTime);
        }
    }

    // =========================================================
    // HELPER FORMAT & SPRITE
    // =========================================================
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
    // KEMBALI KE MAIN MENU DENGAN ROOM PVP TETAP MENYALA
    // =========================================================
    public void ReturnToMainMenu()
    {
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        Time.timeScale = 1f;
        isRaceRunning = false;

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                OpenRoomAndLoadMainMenu();
            }
            else
            {
                // Minta Master Client membuka kembali room & menarik seluruh pemain ke Main Menu
                photonView.RPC(nameof(RPC_RequestReturnRoomToMainMenu), RpcTarget.MasterClient);
            }
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    [PunRPC]
    private void RPC_RequestReturnRoomToMainMenu()
    {
        if (!PhotonNetwork.IsMasterClient || isReturningToMenu) return;

        isReturningToMenu = true;
        OpenRoomAndLoadMainMenu();
    }

    private void OpenRoomAndLoadMainMenu()
    {
        if (PhotonNetwork.CurrentRoom != null)
        {
            PhotonNetwork.CurrentRoom.IsOpen = true;
            PhotonNetwork.CurrentRoom.IsVisible = true;
        }

        PhotonNetwork.LoadLevel(mainMenuSceneName);
    }

    // =========================================================
    // SPAWN MARBLE (MODE PVP)
    // =========================================================
    private void SpawnMarbles()
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && spawnPoints != null && spawnPoints.Length > 0)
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
    }
}