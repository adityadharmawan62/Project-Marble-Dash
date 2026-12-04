using System.Collections.Generic;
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

        SetupPauseSystemUI();
        SpawnMarbles();
        isRaceRunning = true;
    }

    private void Update()
    {
        // Dukungan tombol Escape untuk membuka/menutup Pause
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!isPaused)
            {
                PauseGame();
            }
            else if (settingPanel != null && settingPanel.activeSelf)
            {
                CloseSettingPanel();
            }
            else if (exitPanel != null && exitPanel.activeSelf)
            {
                CloseExitPanel();
            }
            else
            {
                ResumeGame();
            }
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

        // Tombol di dalam PausePanel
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

        // Kontrol di dalam SettingPanel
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

        // Tombol di dalam ExitPanel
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

        // Di mode offline hentikan waktu; di mode online biarkan timeScale = 1 agar Photon tidak disconnect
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