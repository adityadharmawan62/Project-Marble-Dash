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

    [Header("=== UI PAUSE SYSTEM ===")]
    public GameObject pausePanel;
    public Button pauseSettingBtn;
    public Button pauseExitBtn;
    public Button pauseCloseBtn;

    [Header("=== UI SETTING PANEL ===")]
    public GameObject settingPanel;
    public Slider soundSlider;
    public Button settingCloseBtn;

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

        SetupPauseSystemUI();
        SpawnMarbles();
        isRaceRunning = true;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!isPaused)
                PauseGame();
            else if (settingPanel != null && settingPanel.activeSelf)
                CloseSettingPanel();
            else if (exitPanel != null && exitPanel.activeSelf)
                CloseExitPanel();
            else
                ResumeGame();
        }

        if (!isRaceRunning || isPaused) return;

        elapsedTime += Time.deltaTime;

        if (raceTimerText != null)
        {
            raceTimerText.text = FormatRaceTime(elapsedTime);
        }
    }

    // =========================================================
    // SISTEM PAUSE, SETTING & EXIT
    // =========================================================
    private void SetupPauseSystemUI()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingPanel != null) settingPanel.SetActive(false);
        if (exitPanel != null) exitPanel.SetActive(false);

        if (pauseSettingBtn != null)
        {
            pauseSettingBtn.onClick.RemoveAllListeners();
            pauseSettingBtn.onClick.AddListener(OpenSettingPanel);
        }

        if (pauseExitBtn != null)
        {
            pauseExitBtn.onClick.RemoveAllListeners();
            pauseExitBtn.onClick.AddListener(OpenExitPanel);
        }

        if (pauseCloseBtn != null)
        {
            pauseCloseBtn.onClick.RemoveAllListeners();
            pauseCloseBtn.onClick.AddListener(ResumeGame);
        }

        if (soundSlider != null)
        {
            if (AudioManager.instance != null)
            {
                soundSlider.value = AudioManager.instance.GetAudioVolume();
            }

            soundSlider.onValueChanged.RemoveAllListeners();
            soundSlider.onValueChanged.AddListener(OnSoundSliderChanged);
        }

        if (settingCloseBtn != null)
        {
            settingCloseBtn.onClick.RemoveAllListeners();
            settingCloseBtn.onClick.AddListener(CloseSettingPanel);
        }

        if (exitYesBtn != null)
        {
            exitYesBtn.onClick.RemoveAllListeners();
            exitYesBtn.onClick.AddListener(() =>
            {
                exitYesBtn.interactable = false;
                ReturnToMainMenu();
            });
        }

        if (exitNoBtn != null)
        {
            exitNoBtn.onClick.RemoveAllListeners();
            exitNoBtn.onClick.AddListener(CloseExitPanel);
        }
    }

    public void PauseGame()
    {
        isPaused = true;

        if (!PhotonNetwork.IsConnected || !PhotonNetwork.InRoom)
        {
            Time.timeScale = 0f;
        }

        if (pausePanel != null) pausePanel.SetActive(true);
        if (settingPanel != null) settingPanel.SetActive(false);
        if (exitPanel != null) exitPanel.SetActive(false);

        if (Camera.main != null && Camera.main.TryGetComponent(out CameraController camCtrl))
        {
            camCtrl.UnlockCursor();
        }
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingPanel != null) settingPanel.SetActive(false);
        if (exitPanel != null) exitPanel.SetActive(false);

        if (Camera.main != null && Camera.main.TryGetComponent(out CameraController camCtrl))
        {
            camCtrl.LockCursor();
        }
    }

    public void OpenSettingPanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingPanel != null) settingPanel.SetActive(true);

        if (soundSlider != null && AudioManager.instance != null)
        {
            soundSlider.SetValueWithoutNotify(AudioManager.instance.GetAudioVolume());
        }
    }

    public void CloseSettingPanel()
    {
        if (settingPanel != null) settingPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    private void OnSoundSliderChanged(float value)
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.SetSoundVolume(value);
        }
    }

    public void OpenExitPanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (exitPanel != null) exitPanel.SetActive(true);
    }

    public void CloseExitPanel()
    {
        if (exitPanel != null) exitPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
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
    // KEMBALI KE MAIN MENU DENGAN ROOM TETAP TERBUKA
    // =========================================================
    public void ReturnToMainMenu()
    {
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        Time.timeScale = 1f;

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            // Pastikan room tetap terbuka untuk pemain lain / pemilihan map berikutnya
            if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null)
            {
                PhotonNetwork.CurrentRoom.IsOpen = true;
                PhotonNetwork.CurrentRoom.IsVisible = true;
                PhotonNetwork.LoadLevel(mainMenuSceneName);
            }
            else
            {
                // Jika client biasa menekan kembali ke menu tanpa host, minta host menarik semua ke lobby
                // atau jika ingin client keluar sendiri, gunakan LeaveRoom().
                // Agar room tetap terbuka dan semua kembali ke lobby room yang sama:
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
        if (PhotonNetwork.IsMasterClient)
        {
            if (PhotonNetwork.CurrentRoom != null)
            {
                PhotonNetwork.CurrentRoom.IsOpen = true;
                PhotonNetwork.CurrentRoom.IsVisible = true;
            }
            PhotonNetwork.LoadLevel(mainMenuSceneName);
        }
    }

    // =========================================================
    // SPAWN MARBLE (ONLINE & OFFLINE)
    // =========================================================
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
                string aiName = "AI" + i;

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