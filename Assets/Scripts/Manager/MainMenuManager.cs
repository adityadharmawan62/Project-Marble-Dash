using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class MainMenuManager : MonoBehaviourPunCallbacks
{
    [Header("=== KONFIGURASI MAP & PREFAB ===")]
    public string[] availableMapScenes = { "Map 1", "Map 2", "Map 3" };
    public Sprite[] mapSprites;
    public Sprite[] marbleSprites;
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
    public Slider soundVolumeSlider;
    public TMP_Text volumePercentageText;

    [Header("=== TOMBOL CLOSE PANEL ===")]
    public Button closeOptionBtn;
    public Button closeCreditBtn;
    public Button closeExitBtn;
    public Button confirmExitAppBtn;
    public Button leaveRoomAIBtn;
    public Button leaveRoomPvpBtn;

    [Header("=== ROOM AI UI ===")]
    public Transform aiPlayerListContainer;
    public Image aiMarbleImg;
    public TMP_Text aiMarbleTypeText;
    public Button aiPrevBtn;
    public Button aiNextBtn;
    public TMP_Dropdown maxAIDropdown;
    public Button aiStartBtn;

    [Header("=== ROOM AI MAP UI ===")]
    public Image aiMapImg;
    public TMP_Text aiMapNameText;
    public Button aiMapPrevBtn;
    public Button aiMapNextBtn;

    [Header("=== ROOM PVP UI ===")]
    public Transform pvpPlayerListContainer;
    public Image pvpMarbleImg;
    public TMP_Text pvpMarbleTypeText;
    public Button pvpPrevBtn;
    public Button pvpNextBtn;
    public TMP_Dropdown maxPlayerDropdown;
    public Button pvpStartBtn;

    [Header("=== ROOM PVP MAP UI ===")]
    public Image pvpMapImg;
    public TMP_Text pvpMapNameText;
    public Button pvpMapPrevBtn;
    public Button pvpMapNextBtn; 

    // Variabel Internal
    private int currentMarbleIndex = 0;
    private int currentMapIndex = 0;
    private int currentMaxAI = 1;
    private int currentMaxPlayers = 2;
    private bool isConnectedToMaster = false;

    // Key PlayerPrefs & Photon Properties
    public const string PREF_PLAYER_NAME = "PlayerName";
    public const string PREF_MARBLE_INDEX = "SelectedMarble";
    public const string PREF_MAP_INDEX = "SelectedMap";
    public const string PREF_IS_AI_MODE = "IsAIMode";
    public const string PREF_AI_COUNT = "AICount";
    public const string PREF_SOUND_VOLUME = "SoundVolume";
    private const string PREF_RETURN_AI_ROOM = "ReturningFromAIMatch";

    private void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        InitializeUI();
        InitializeAudioSlider();
        SetupListeners();

        // Pastikan terhubung ke Photon Master Server jika belum terkoneksi
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
        else
        {
            isConnectedToMaster = PhotonNetwork.IsConnectedAndReady;
        }

        // 1. Jika kembali dari balapan PvP dan masih berada di dalam Room Photon
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            ShowOnlyPanel(roomPvpPanel);
            SyncMapIndexFromRoom();
            UpdateMarbleDisplay();
            UpdateMapDisplay();
            RefreshPvpPlayerList();
            UpdatePvpHostControls();
            return;
        }

        // 2. Jika kembali dari balapan AI, buka kembali Room AI secara otomatis
        if (PlayerPrefs.GetInt(PREF_IS_AI_MODE, 0) == 1 && PlayerPrefs.GetInt(PREF_RETURN_AI_ROOM, 0) == 1)
        {
            PlayerPrefs.SetInt(PREF_RETURN_AI_ROOM, 0);
            ShowOnlyPanel(roomAIPanel);
            UpdateMarbleDisplay();
            UpdateMapDisplay();
            RefreshAIPlayerList();
        }
    }

    private void InitializeUI()
    {
        string savedName = PlayerPrefs.GetString(PREF_PLAYER_NAME, "Player_" + Random.Range(100, 999));
        playerNameInput.text = savedName;
        PhotonNetwork.NickName = savedName;

        currentMarbleIndex = Mathf.Clamp(PlayerPrefs.GetInt(PREF_MARBLE_INDEX, 0), 0, Mathf.Max(0, marbleSprites.Length - 1));
        currentMapIndex = Mathf.Clamp(PlayerPrefs.GetInt(PREF_MAP_INDEX, 0), 0, Mathf.Max(0, availableMapScenes.Length - 1));

        // Setup Dropdown Max AI (1 - 5)
        maxAIDropdown.ClearOptions();
        maxAIDropdown.AddOptions(new List<string> { "1 AI", "2 AI", "3 AI", "4 AI", "5 AI" });
        maxAIDropdown.value = 0;
        currentMaxAI = 1;

        // Setup Dropdown Max Player PvP (2 - 6)
        maxPlayerDropdown.ClearOptions();
        maxPlayerDropdown.AddOptions(new List<string> { "2 Players", "3 Players", "4 Players", "5 Players", "6 Players" });
        maxPlayerDropdown.value = 0;
        currentMaxPlayers = 2;

        UpdateMarbleDisplay();
        UpdateMapDisplay();
        CloseAllPanels();
    }

    private void InitializeAudioSlider()
    {
        if (soundVolumeSlider == null) return;

        soundVolumeSlider.minValue = 0f;
        soundVolumeSlider.maxValue = 1f;

        float defaultVol = AudioManager.instance != null ? AudioManager.instance.GetAudioVolume() : 1f;
        float savedVolume = PlayerPrefs.GetFloat(PREF_SOUND_VOLUME, defaultVol);

        soundVolumeSlider.value = savedVolume;
        ApplySoundVolume(savedVolume);
    }

    private void SetupListeners()
    {
        playerNameInput.onValueChanged.AddListener(OnPlayerNameChanged);

        if (soundVolumeSlider != null)
            soundVolumeSlider.onValueChanged.AddListener(OnSoundVolumeChanged);

        aiBtn.onClick.AddListener(OpenRoomAI);
        buatRoomBtn.onClick.AddListener(CreatePvpRoom);
        joinRoomBtn.onClick.AddListener(JoinPvpRoom);
        optionBtn.onClick.AddListener(() => ShowOnlyPanel(optionPanel));
        creditBtn.onClick.AddListener(() => ShowOnlyPanel(creditPanel));
        exitBtn.onClick.AddListener(() => ShowOnlyPanel(exitPanel));

        closeOptionBtn.onClick.AddListener(() => optionPanel.SetActive(false));
        closeCreditBtn.onClick.AddListener(() => creditPanel.SetActive(false));
        closeExitBtn.onClick.AddListener(() => exitPanel.SetActive(false));
        if (confirmExitAppBtn != null) confirmExitAppBtn.onClick.AddListener(QuitApplication);

        // Kontrol Room AI (Marble & Map)
        aiPrevBtn.onClick.AddListener(() => ChangeMarble(-1));
        aiNextBtn.onClick.AddListener(() => ChangeMarble(1));
        if (aiMapPrevBtn != null) aiMapPrevBtn.onClick.AddListener(() => ChangeMap(-1));
        if (aiMapNextBtn != null) aiMapNextBtn.onClick.AddListener(() => ChangeMap(1));
        maxAIDropdown.onValueChanged.AddListener(OnMaxAIChanged);
        aiStartBtn.onClick.AddListener(StartAIGame);
        if (leaveRoomAIBtn != null) leaveRoomAIBtn.onClick.AddListener(CloseAllPanels);

        // Kontrol Room PvP (Marble & Map)
        pvpPrevBtn.onClick.AddListener(() => ChangeMarble(-1));
        pvpNextBtn.onClick.AddListener(() => ChangeMarble(1));
        if (pvpMapPrevBtn != null) pvpMapPrevBtn.onClick.AddListener(() => ChangeMap(-1));
        if (pvpMapNextBtn != null) pvpMapNextBtn.onClick.AddListener(() => ChangeMap(1));
        maxPlayerDropdown.onValueChanged.AddListener(OnMaxPlayerChanged);
        pvpStartBtn.onClick.AddListener(StartPvpGame);
        if (leaveRoomPvpBtn != null) leaveRoomPvpBtn.onClick.AddListener(LeavePvpRoom);
    }

    private string GetSelectedMapScene()
    {
        if (availableMapScenes == null || availableMapScenes.Length == 0) return "Map 1";
        return availableMapScenes[Mathf.Clamp(currentMapIndex, 0, availableMapScenes.Length - 1)];
    }

    private void ShowOnlyPanel(GameObject targetPanel)
    {
        CloseAllPanels();
        if (targetPanel != null) targetPanel.SetActive(true);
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

    #region === PENGATURAN VOLUME SUARA ===

    private void OnSoundVolumeChanged(float value)
    {
        ApplySoundVolume(value);
        PlayerPrefs.SetFloat(PREF_SOUND_VOLUME, value);
    }

    private void ApplySoundVolume(float volume)
    {
        if (AudioManager.instance != null)
            AudioManager.instance.SetSoundVolume(volume);

        if (volumePercentageText != null)
            volumePercentageText.text = Mathf.RoundToInt(volume * 100f) + "%";
    }

    #endregion

    #region === NAMA PLAYER, KUSTOMISASI MARBLE & PEMILIHAN MAP ===

    private void OnPlayerNameChanged(string newName)
    {
        string finalName = string.IsNullOrWhiteSpace(newName) ? "Player" : newName;
        PhotonNetwork.NickName = finalName;
        PlayerPrefs.SetString(PREF_PLAYER_NAME, finalName);

        if (roomAIPanel != null && roomAIPanel.activeSelf)
            RefreshAIPlayerList();
    }

    private void ChangeMarble(int direction)
    {
        if (marbleSprites == null || marbleSprites.Length == 0) return;

        currentMarbleIndex = (currentMarbleIndex + direction + marbleSprites.Length) % marbleSprites.Length;
        UpdateMarbleDisplay();

        PlayerPrefs.SetInt(PREF_MARBLE_INDEX, currentMarbleIndex);
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { PREF_MARBLE_INDEX, currentMarbleIndex } });
        }
    }

    private void UpdateMarbleDisplay()
    {
        if (marbleSprites == null || marbleSprites.Length == 0) return;

        string marbleLabel = "Marble " + (currentMarbleIndex + 1);
        Sprite selectedSprite = marbleSprites[currentMarbleIndex];

        if (aiMarbleImg != null) aiMarbleImg.sprite = selectedSprite;
        if (aiMarbleTypeText != null) aiMarbleTypeText.text = marbleLabel;

        if (pvpMarbleImg != null) pvpMarbleImg.sprite = selectedSprite;
        if (pvpMarbleTypeText != null) pvpMarbleTypeText.text = marbleLabel;
    }

    private void ChangeMap(int direction)
    {
        if (availableMapScenes == null || availableMapScenes.Length == 0) return;

        // Di mode PvP, hanya Master Client (Host) yang boleh mengganti map
        if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) return;

        currentMapIndex = (currentMapIndex + direction + availableMapScenes.Length) % availableMapScenes.Length;
        UpdateMapDisplay();

        PlayerPrefs.SetInt(PREF_MAP_INDEX, currentMapIndex);

        // Sinkronkan pilihan map ke seluruh pemain di dalam Room Photon
        if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { PREF_MAP_INDEX, currentMapIndex } });
        }
    }

    private void UpdateMapDisplay()
    {
        if (availableMapScenes == null || availableMapScenes.Length == 0) return;

        int safeIndex = Mathf.Clamp(currentMapIndex, 0, availableMapScenes.Length - 1);
        string mapLabel = availableMapScenes[safeIndex];
        Sprite selectedMapSprite = (mapSprites != null && safeIndex < mapSprites.Length) ? mapSprites[safeIndex] : null;

        // Update UI Map di Room AI
        if (aiMapImg != null && selectedMapSprite != null) aiMapImg.sprite = selectedMapSprite;
        if (aiMapNameText != null) aiMapNameText.text = mapLabel;

        // Update UI Map di Room PvP
        if (pvpMapImg != null && selectedMapSprite != null) pvpMapImg.sprite = selectedMapSprite;
        if (pvpMapNameText != null) pvpMapNameText.text = mapLabel;
    }

    private void SyncMapIndexFromRoom()
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(PREF_MAP_INDEX, out object mapVal))
        {
            currentMapIndex = Mathf.Clamp((int)mapVal, 0, Mathf.Max(0, availableMapScenes.Length - 1));
        }
    }

    #endregion

    #region === ALUR MODE AI (OFFLINE / LOKAL) ===

    private void OpenRoomAI()
    {
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LeaveRoom();

        ShowOnlyPanel(roomAIPanel);
        UpdateMarbleDisplay();
        UpdateMapDisplay();
        RefreshAIPlayerList();
    }

    private void OnMaxAIChanged(int index)
    {
        currentMaxAI = index + 1;
        RefreshAIPlayerList();
    }

    private void RefreshAIPlayerList()
    {
        foreach (Transform child in aiPlayerListContainer)
            Destroy(child.gameObject);

        string pName = string.IsNullOrWhiteSpace(playerNameInput.text) ? "Player" : playerNameInput.text;
        SpawnPlayerItem(aiPlayerListContainer, pName);

        for (int i = 1; i <= currentMaxAI; i++)
            SpawnPlayerItem(aiPlayerListContainer, "AI" + i);
    }

    private void StartAIGame()
    {
        PlayerPrefs.SetInt(PREF_IS_AI_MODE, 1);
        PlayerPrefs.SetInt(PREF_RETURN_AI_ROOM, 1);
        PlayerPrefs.SetInt(PREF_AI_COUNT, currentMaxAI);
        PlayerPrefs.SetInt(PREF_MARBLE_INDEX, currentMarbleIndex);
        PlayerPrefs.SetInt(PREF_MAP_INDEX, currentMapIndex);
        PlayerPrefs.Save();

        SceneManager.LoadScene(GetSelectedMapScene());
    }

    #endregion

    #region === ALUR MODE PVP (PHOTON PUN 2) ===

    private void CreatePvpRoom()
    {
        if (!isConnectedToMaster)
        {
            Debug.LogWarning("Belum terhubung ke Photon Master Server. Menghubungkan ulang...");
            PhotonNetwork.ConnectUsingSettings();
            return;
        }

        ShowOnlyPanel(roomPvpPanel);
        UpdateMarbleDisplay();
        UpdateMapDisplay();
        UpdatePvpHostControls(true);

        foreach (Transform child in pvpPlayerListContainer)
            Destroy(child.gameObject);

        string localName = string.IsNullOrWhiteSpace(playerNameInput.text) ? "Player" : playerNameInput.text;
        SpawnPlayerItem(pvpPlayerListContainer, localName);

        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { PREF_MARBLE_INDEX, currentMarbleIndex } });

        string roomName = "Room_" + Random.Range(1000, 9999);
        RoomOptions options = new RoomOptions
        {
            MaxPlayers = (byte)currentMaxPlayers,
            IsVisible = true,
            IsOpen = true,
            CustomRoomProperties = new Hashtable { { PREF_MAP_INDEX, currentMapIndex } }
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

        ShowOnlyPanel(searchRoomPanel);
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { PREF_MARBLE_INDEX, currentMarbleIndex } });
        PhotonNetwork.JoinRandomRoom();
    }

    private void OnMaxPlayerChanged(int index)
    {
        currentMaxPlayers = index + 2;
        if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
            PhotonNetwork.CurrentRoom.MaxPlayers = (byte)currentMaxPlayers;
    }

    private void RefreshPvpPlayerList()
    {
        foreach (Transform child in pvpPlayerListContainer)
            Destroy(child.gameObject);

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            string displayName = string.IsNullOrEmpty(p.NickName) ? "Player" : p.NickName;
            SpawnPlayerItem(pvpPlayerListContainer, displayName);
        }
    }

    private void UpdatePvpHostControls(bool? forceMasterState = null)
    {
        bool isMaster = forceMasterState ?? PhotonNetwork.IsMasterClient;

        if (pvpStartBtn != null) pvpStartBtn.gameObject.SetActive(isMaster);
        if (maxPlayerDropdown != null) maxPlayerDropdown.interactable = isMaster;
        if (pvpMapPrevBtn != null) pvpMapPrevBtn.gameObject.SetActive(isMaster);
        if (pvpMapNextBtn != null) pvpMapNextBtn.gameObject.SetActive(isMaster);
    }

    private void StartPvpGame()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        PlayerPrefs.SetInt(PREF_IS_AI_MODE, 0);
        PlayerPrefs.SetInt(PREF_MAP_INDEX, currentMapIndex);
        PlayerPrefs.Save();

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        PhotonNetwork.LoadLevel(GetSelectedMapScene());
    }

    private void LeavePvpRoom()
    {
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LeaveRoom();
        else
            CloseAllPanels();
    }

    #endregion

    #region === PHOTON CALLBACKS ===

    public override void OnConnectedToMaster()
    {
        isConnectedToMaster = true;
        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedRoom()
    {
        ShowOnlyPanel(roomPvpPanel);
        SyncMapIndexFromRoom();
        UpdateMarbleDisplay();
        UpdateMapDisplay();
        RefreshPvpPlayerList();
        UpdatePvpHostControls();

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.MaxPlayers = (byte)currentMaxPlayers;
            PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { PREF_MAP_INDEX, currentMapIndex } });
        }
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.TryGetValue(PREF_MAP_INDEX, out object mapVal))
        {
            currentMapIndex = Mathf.Clamp((int)mapVal, 0, Mathf.Max(0, availableMapScenes.Length - 1));
            UpdateMapDisplay();
        }
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError("Gagal membuat room: " + message);
        CloseAllPanels();
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        Debug.Log("Tidak ada room tersedia: " + message);
        CloseAllPanels();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer) => RefreshPvpPlayerList();
    public override void OnPlayerLeftRoom(Player otherPlayer) => RefreshPvpPlayerList();

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        UpdatePvpHostControls();
    }

    public override void OnLeftRoom() => CloseAllPanels();

    #endregion

    #region === HELPER ===

    private void SpawnPlayerItem(Transform container, string playerNameText)
    {
        if (playerRoomPrefab == null || container == null) return;

        GameObject item = Instantiate(playerRoomPrefab, container);
        TMP_Text textComp = item.GetComponentInChildren<TMP_Text>();
        if (textComp != null) textComp.text = playerNameText;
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