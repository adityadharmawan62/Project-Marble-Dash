using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro; // Menggunakan TextMeshPro (Standar UI Unity Modern)
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class MainMenuManager : MonoBehaviourPunCallbacks
{
    [Header("=== KONFIGURASI SCENE & PREFAB ===")]
    [Tooltip("Nama scene level 1 yang akan diload")]
    public string level1SceneAIMode = "Level 1";
    public string level1ScenePVPMode = "Level 1";
    [Tooltip("Prefab item player di dalam list room (harus punya komponen TMP_Text)")]
    public GameObject playerRoomPrefab;

    [Header("=== MAIN MENU UI ===")]
    public TMP_InputField playerNameInput;
    public Button aiBtn;
    public Button buatRoomBtn;
    public Button joinRoomBtn;
    public Button optionBtn;
    public Button creditBtn;
    public Button exitBtn;

    [Header("=== PANEL UTAMA & POPUP ===")]
    public GameObject roomAIPanel;
    public GameObject roomPvpPanel;
    public GameObject searchRoomPanel;
    public GameObject optionPanel;
    public GameObject creditPanel;
    public GameObject exitPanel;

    [Header("=== OPTION PANEL UI (AUDIO) ===")]
    [Tooltip("Slider untuk mengatur volume suara (Min Value: 0, Max Value: 1)")]
    public Slider soundVolumeSlider;
    [Tooltip("Opsional: Teks persentase volume (misal: 100%)")]
    public TMP_Text volumePercentageText;

    [Header("=== TOMBOL CLOSE PANEL ===")]
    public Button closeOptionBtn;
    public Button closeCreditBtn;
    public Button closeExitBtn;
    public Button confirmExitAppBtn; // Opsional: Tombol "Yes" di dalam ExitPanel
    public Button leaveRoomAIBtn;    // Tombol kembali dari RoomAI
    public Button leaveRoomPvpBtn;   // Tombol kembali dari RoomPvp

    [Header("=== ROOM AI UI ===")]
    public Transform aiPlayerListContainer; // Tempat spawn PlayerRoomPrefab di RoomAI
    public Image aiMarbleImg;
    public TMP_Text aiMarbleTypeText;
    public Button aiPrevBtn;
    public Button aiNextBtn;
    public TMP_Dropdown maxAIDropdown;
    public Button aiStartBtn;

    [Header("=== ROOM PVP UI ===")]
    public Transform pvpPlayerListContainer; // Tempat spawn PlayerRoomPrefab di RoomPvp
    public Image pvpMarbleImg;
    public TMP_Text pvpMarbleTypeText;
    public Button pvpPrevBtn;
    public Button pvpNextBtn;
    public TMP_Dropdown maxPlayerDropdown;
    public Button pvpStartBtn;

    [Header("=== DATA KELERENG (MARBLE) ===")]
    [Tooltip("Masukkan 3 Sprite gambar kelereng secara berurutan")]
    public Sprite[] marbleSprites; 

    // Variabel Internal
    private int currentMarbleIndex = 0;
    private int currentMaxAI = 1;
    private int currentMaxPlayers = 2;
    private bool isConnectedToMaster = false;

    // Key untuk menyimpan data ke PlayerPrefs
    public const string PREF_PLAYER_NAME = "PlayerName";
    public const string PREF_MARBLE_INDEX = "SelectedMarble";
    public const string PREF_IS_AI_MODE = "IsAIMode";
    public const string PREF_AI_COUNT = "AICount";
    public const string PREF_SOUND_VOLUME = "SoundVolume";

    private void Start()
    {
        // Sinkronisasi scene otomatis untuk Photon PUN 2
        PhotonNetwork.AutomaticallySyncScene = true;

        // Inisialisasi Awal UI & Audio
        InitializeUI();
        InitializeAudioSlider();
        SetupListeners();

        // Koneksi ke Photon Server di background saat menu dibuka
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
        else
        {
            isConnectedToMaster = true;
        }
    }

    private void InitializeUI()
    {
        // Set nama default jika kosong
        string savedName = PlayerPrefs.GetString(PREF_PLAYER_NAME, "Player_" + Random.Range(100, 999));
        playerNameInput.text = savedName;
        PhotonNetwork.NickName = savedName;

        // Setup Dropdown Max AI (1 sampai 5)
        maxAIDropdown.ClearOptions();
        List<string> aiOptions = new List<string> { "1 AI", "2 AI", "3 AI", "4 AI", "5 AI" };
        maxAIDropdown.AddOptions(aiOptions);
        maxAIDropdown.value = 0; // Default 1 AI
        currentMaxAI = 1;

        // Setup Dropdown Max Player PvP (2 sampai 6)
        maxPlayerDropdown.ClearOptions();
        List<string> playerOptions = new List<string> { "2 Players", "3 Players", "4 Players", "5 Players", "6 Players" };
        maxPlayerDropdown.AddOptions(playerOptions);
        maxPlayerDropdown.value = 0; // Default 2 Players
        currentMaxPlayers = 2;

        // Update tampilan Marble awal
        UpdateMarbleDisplay();

        // Pastikan semua panel tertutup di awal
        CloseAllPanels();
    }

    private void InitializeAudioSlider()
    {
        if (soundVolumeSlider == null) return;

        // Pastikan rentang slider 0 hingga 1
        soundVolumeSlider.minValue = 0f;
        soundVolumeSlider.maxValue = 1f;

        // Ambil nilai default dari AudioManager atau PlayerPrefs
        float defaultVol = AudioManager.instance != null ? AudioManager.instance.GetAudioVolume() : 1f;
        float savedVolume = PlayerPrefs.GetFloat(PREF_SOUND_VOLUME, defaultVol);

        soundVolumeSlider.value = savedVolume;
        ApplySoundVolume(savedVolume);
    }

    private void SetupListeners()
    {
        // Input Nama
        playerNameInput.onValueChanged.AddListener(OnPlayerNameChanged);

        // Slider Volume Suara
        if (soundVolumeSlider != null)
        {
            soundVolumeSlider.onValueChanged.AddListener(OnSoundVolumeChanged);
        }

        // Tombol Menu Utama -> Semua menutup panel lain secara otomatis sebelum membuka panel target
        aiBtn.onClick.AddListener(OpenRoomAI);
        buatRoomBtn.onClick.AddListener(CreatePvpRoom);
        joinRoomBtn.onClick.AddListener(JoinPvpRoom);
        optionBtn.onClick.AddListener(() => ShowOnlyPanel(optionPanel));
        creditBtn.onClick.AddListener(() => ShowOnlyPanel(creditPanel));
        exitBtn.onClick.AddListener(() => ShowOnlyPanel(exitPanel));

        // Tombol Close Popup
        closeOptionBtn.onClick.AddListener(() => optionPanel.SetActive(false));
        closeCreditBtn.onClick.AddListener(() => creditPanel.SetActive(false));
        closeExitBtn.onClick.AddListener(() => exitPanel.SetActive(false));
        if (confirmExitAppBtn != null) confirmExitAppBtn.onClick.AddListener(QuitApplication);

        // Kontrol Room AI
        aiPrevBtn.onClick.AddListener(() => ChangeMarble(-1));
        aiNextBtn.onClick.AddListener(() => ChangeMarble(1));
        maxAIDropdown.onValueChanged.AddListener(OnMaxAIChanged);
        aiStartBtn.onClick.AddListener(StartAIGame);
        if (leaveRoomAIBtn != null) leaveRoomAIBtn.onClick.AddListener(BackToMainMenu);

        // Kontrol Room PvP
        pvpPrevBtn.onClick.AddListener(() => ChangeMarble(-1));
        pvpNextBtn.onClick.AddListener(() => ChangeMarble(1));
        maxPlayerDropdown.onValueChanged.AddListener(OnMaxPlayerChanged);
        pvpStartBtn.onClick.AddListener(StartPvpGame);
        if (leaveRoomPvpBtn != null) leaveRoomPvpBtn.onClick.AddListener(LeavePvpRoom);
    }

    /// <summary>
    /// Menutup seluruh panel terlebih dahulu lalu mengaktifkan hanya satu panel yang dituju.
    /// </summary>
    private void ShowOnlyPanel(GameObject targetPanel)
    {
        CloseAllPanels();
        if (targetPanel != null)
        {
            targetPanel.SetActive(true);
        }
    }

    private void CloseAllPanels()
    {
        if (roomAIPanel != null) roomAIPanel.SetActive(false);
        if (roomPvpPanel != null) roomPvpPanel.SetActive(false);
        if (searchRoomPanel != null) searchRoomPanel.SetActive(false);
        if (optionPanel != null) optionPanel.SetActive(false);
        if (creditPanel != null) creditPanel.SetActive(false);
        if (exitPanel != null) exitPanel.SetActive(false);
    }

    private void BackToMainMenu()
    {
        CloseAllPanels();
    }

    #region === PENGATURAN VOLUME SUARA ===

    private void OnSoundVolumeChanged(float value)
    {
        ApplySoundVolume(value);
        PlayerPrefs.SetFloat(PREF_SOUND_VOLUME, value);
    }

    private void ApplySoundVolume(float volume)
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.SetSoundVolume(volume);
        }

        if (volumePercentageText != null)
        {
            volumePercentageText.text = Mathf.RoundToInt(volume * 100f) + "%";
        }
    }

    #endregion

    #region === NAMA PLAYER & KUSTOMISASI MARBLE ===

    private void OnPlayerNameChanged(string newName)
    {
        string finalName = string.IsNullOrWhiteSpace(newName) ? "Player" : newName;
        PhotonNetwork.NickName = finalName;
        PlayerPrefs.SetString(PREF_PLAYER_NAME, finalName);

        // Jika sedang berada di RoomAI, langsung perbarui daftar nama
        if (roomAIPanel.activeSelf)
        {
            RefreshAIPlayerList();
        }
    }

    private void ChangeMarble(int direction)
    {
        if (marbleSprites == null || marbleSprites.Length == 0) return;

        currentMarbleIndex += direction;
        if (currentMarbleIndex >= marbleSprites.Length) currentMarbleIndex = 0;
        if (currentMarbleIndex < 0) currentMarbleIndex = marbleSprites.Length - 1;

        UpdateMarbleDisplay();

        // Simpan ke PlayerPrefs & Photon Custom Properties (agar terbaca di Level 1)
        PlayerPrefs.SetInt(PREF_MARBLE_INDEX, currentMarbleIndex);
        if (PhotonNetwork.IsConnected)
        {
            Hashtable props = new Hashtable { { PREF_MARBLE_INDEX, currentMarbleIndex } };
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        }
    }

    private void UpdateMarbleDisplay()
    {
        if (marbleSprites == null || marbleSprites.Length == 0) return;

        // Format teks "Marble 1" hingga "Marble 3"
        string marbleLabel = "Marble " + (currentMarbleIndex + 1);
        Sprite selectedSprite = marbleSprites[currentMarbleIndex];

        // Update UI di Room AI
        if (aiMarbleImg != null) aiMarbleImg.sprite = selectedSprite;
        if (aiMarbleTypeText != null) aiMarbleTypeText.text = marbleLabel;

        // Update UI di Room PvP
        if (pvpMarbleImg != null) pvpMarbleImg.sprite = selectedSprite;
        if (pvpMarbleTypeText != null) pvpMarbleTypeText.text = marbleLabel;
    }

    #endregion

    #region === ALUR MODE AI (OFFLINE / LOKAL) ===

    private void OpenRoomAI()
    {
        // Jika sebelumnya sedang berada di dalam room Photon, keluar otomatis
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }

        ShowOnlyPanel(roomAIPanel);
        UpdateMarbleDisplay();
        RefreshAIPlayerList();
    }

    private void OnMaxAIChanged(int index)
    {
        // Index 0 = 1 AI, Index 4 = 5 AI
        currentMaxAI = index + 1;
        RefreshAIPlayerList();
    }

    private void RefreshAIPlayerList()
    {
        // Bersihkan daftar lama
        foreach (Transform child in aiPlayerListContainer)
        {
            Destroy(child.gameObject);
        }

        // 1. Spawn Prefab untuk Player Utama
        string pName = string.IsNullOrWhiteSpace(playerNameInput.text) ? "Player" : playerNameInput.text;
        SpawnPlayerItem(aiPlayerListContainer, pName);

        // 2. Spawn Prefab untuk AI sesuai jumlah dropdown ("AI1", "AI2", dst)
        for (int i = 1; i <= currentMaxAI; i++)
        {
            SpawnPlayerItem(aiPlayerListContainer, "AI" + i);
        }
    }

    private void StartAIGame()
    {
        // Simpan konfigurasi AI untuk dibaca saat scene Level 1 dimuat
        PlayerPrefs.SetInt(PREF_IS_AI_MODE, 1);
        PlayerPrefs.SetInt(PREF_AI_COUNT, currentMaxAI);
        PlayerPrefs.SetInt(PREF_MARBLE_INDEX, currentMarbleIndex);
        PlayerPrefs.Save();

        // Putuskan koneksi online sementara atau gunakan OfflineMode Photon
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }

        SceneManager.LoadScene(level1SceneAIMode);
    }

    #endregion

    #region === ALUR MODE PVP (PHOTON PUN 2) ===

    private void CreatePvpRoom()
    {
        if (!isConnectedToMaster)
        {
            Debug.LogWarning("Belum terhubung ke Photon Master Server. Mencoba menghubungkan ulang...");
            PhotonNetwork.ConnectUsingSettings();
            return;
        }

        // Tutup semua panel lain dan langsung aktifkan RoomPvp tanpa SearchRoomPanel
        ShowOnlyPanel(roomPvpPanel);
        UpdateMarbleDisplay();

        // Tampilkan kontrol Master Client secara langsung
        pvpStartBtn.gameObject.SetActive(true);
        maxPlayerDropdown.interactable = true;

        // Tampilkan nama pemain lokal terlebih dahulu sebelum Photon selesai membuat room di background
        foreach (Transform child in pvpPlayerListContainer)
        {
            Destroy(child.gameObject);
        }
        string localName = string.IsNullOrWhiteSpace(playerNameInput.text) ? "Player" : playerNameInput.text;
        SpawnPlayerItem(pvpPlayerListContainer, localName);

        // Simpan pilihan marble ke Custom Properties sebelum masuk room
        Hashtable props = new Hashtable { { PREF_MARBLE_INDEX, currentMarbleIndex } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);

        // Buat room dengan maksimal pemain awal sesuai dropdown
        string roomName = "Room_" + Random.Range(1000, 9999);
        RoomOptions options = new RoomOptions
        {
            MaxPlayers = (byte)currentMaxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        PhotonNetwork.CreateRoom(roomName, options);
    }

    private void JoinPvpRoom()
    {
        if (!isConnectedToMaster)
        {
            Debug.LogWarning("Belum terhubung ke Photon Master Server.");
            PhotonNetwork.ConnectUsingSettings();
            return;
        }

        // Tutup semua panel lain dan aktifkan SearchRoomPanel selama mencari/memuat room
        ShowOnlyPanel(searchRoomPanel);

        Hashtable props = new Hashtable { { PREF_MARBLE_INDEX, currentMarbleIndex } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);

        // Gabung ke room acak yang tersedia
        PhotonNetwork.JoinRandomRoom();
    }

    private void OnMaxPlayerChanged(int index)
    {
        // Index 0 = 2 Players, Index 4 = 6 Players
        currentMaxPlayers = index + 2;

        // Jika Master Client mengubah dropdown saat sudah di dalam RoomPvp, perbarui MaxPlayers room
        if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.MaxPlayers = (byte)currentMaxPlayers;
        }
    }

    private void RefreshPvpPlayerList()
    {
        foreach (Transform child in pvpPlayerListContainer)
        {
            Destroy(child.gameObject);
        }

        // Loop seluruh player yang ada di dalam Photon Room saat ini
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            string displayName = string.IsNullOrEmpty(p.NickName) ? "Player" : p.NickName;
            SpawnPlayerItem(pvpPlayerListContainer, displayName);
        }
    }

    private void StartPvpGame()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        // Tandai bukan mode AI
        PlayerPrefs.SetInt(PREF_IS_AI_MODE, 0);
        PlayerPrefs.Save();

        // Kunci room agar tidak ada yang masuk saat game dimulai
        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        // Pindah ke Level 1 untuk semua pemain di room
        PhotonNetwork.LoadLevel(level1ScenePVPMode);
    }

    private void LeavePvpRoom()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            BackToMainMenu();
        }
    }

    #endregion

    #region === PHOTON CALLBACKS ===

    public override void OnConnectedToMaster()
    {
        isConnectedToMaster = true;
        PhotonNetwork.JoinLobby();
        Debug.Log("Terhubung ke Photon Master Server.");
    }

    public override void OnJoinedRoom()
    {
        // Tutup SearchRoomPanel dan masuk otomatis ke RoomPvp
        ShowOnlyPanel(roomPvpPanel);

        UpdateMarbleDisplay();
        RefreshPvpPlayerList();

        // Atur visibilitas StartBtn dan MaxPlayerDropDown: hanya Master Client yang bisa melihat/mengatur
        bool isMaster = PhotonNetwork.IsMasterClient;
        pvpStartBtn.gameObject.SetActive(isMaster);
        maxPlayerDropdown.interactable = isMaster;

        if (isMaster)
        {
            PhotonNetwork.CurrentRoom.MaxPlayers = (byte)currentMaxPlayers;
        }
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError("Gagal membuat room: " + message);
        BackToMainMenu();
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        Debug.Log("Tidak ada room tersedia: " + message);
        BackToMainMenu();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshPvpPlayerList();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        RefreshPvpPlayerList();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        // Jika Master Client keluar, berikan tombol Start ke Master Client yang baru
        bool isMaster = PhotonNetwork.IsMasterClient;
        pvpStartBtn.gameObject.SetActive(isMaster);
        maxPlayerDropdown.interactable = isMaster;
    }

    public override void OnLeftRoom()
    {
        BackToMainMenu();
    }

    #endregion

    #region === HELPER ===

    private void SpawnPlayerItem(Transform container, string playerNameText)
    {
        if (playerRoomPrefab == null || container == null) return;

        GameObject item = Instantiate(playerRoomPrefab, container);
        TMP_Text textComp = item.GetComponentInChildren<TMP_Text>();
        if (textComp != null)
        {
            textComp.text = playerNameText;
        }
    }

    private void QuitApplication()
    {
        Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    #endregion
}