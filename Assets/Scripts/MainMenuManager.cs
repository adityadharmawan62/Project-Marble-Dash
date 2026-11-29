using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro; // Pastikan menggunakan TextMeshPro
using Photon.Pun;
using Photon.Realtime;

public class MainMenuManager : MonoBehaviourPunCallbacks
{
    public static MainMenuManager Instance;

    [Header("Scene Settings")]
    [SerializeField] private string level1SceneName = "Level 1";

    [Header("Main Menu UI")]
    [SerializeField] private TMP_InputField playerNameInputField;
    [SerializeField] private Button playButton;
    [SerializeField] private Button optionButton;
    [SerializeField] private Button creditButton;
    [SerializeField] private Button quitButton;

    [Header("Panels")]
    [SerializeField] private GameObject selectModePanel;
    [SerializeField] private GameObject pvpPanel;
    [SerializeField] private GameObject createRoomPanel;
    [SerializeField] private GameObject joinRoomPanel;
    [SerializeField] private GameObject roomPanel;
    [SerializeField] private GameObject optionPanel;
    [SerializeField] private GameObject creditPanel;

    [Header("Select Mode Panel Buttons")]
    [SerializeField] private Button selectModeBackBtn;
    [SerializeField] private Button aiBtn;
    [SerializeField] private Button pvpBtn;

    [Header("PvP Panel Buttons")]
    [SerializeField] private Button pvpBackBtn;
    [SerializeField] private Button createRoomBtn;
    [SerializeField] private Button joinRoomBtn;

    [Header("Create Room Panel UI")]
    [SerializeField] private TMP_InputField roomNameInputField;
    [SerializeField] private TMP_InputField maxPlayerInputField;
    [SerializeField] private Button createBtn;
    [SerializeField] private Button cancelCreateBtn;

    [Header("Join Room Panel UI")]
    [SerializeField] private Button joinRoomBackBtn;
    [SerializeField] private Transform roomListContent; // Content dari ScrollView List Room
    [SerializeField] private GameObject listRoomPrefab;

    [Header("Room Panel UI")]
    [SerializeField] private Transform playerListContent; // Content/Parent untuk List Player
    [SerializeField] private GameObject listPlayerPrefab;
    [SerializeField] private Button roomPlayBtn;
    [SerializeField] private Button roomExitBtn;

    [Header("Option & Credit Buttons")]
    [SerializeField] private Button optionCloseBtn;
    [SerializeField] private Button creditCloseBtn;

    // Menyimpan daftar prefab yang sedang aktif agar mudah di-update
    private Dictionary<string, GameObject> roomListItems = new Dictionary<string, GameObject>();
    private Dictionary<int, GameObject> playerListItems = new Dictionary<int, GameObject>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // Penting: Agar saat MasterClient pindah scene, semua client ikut pindah
        PhotonNetwork.AutomaticallySyncScene = true;

        // Batasan input karakter sesuai spesifikasi
        roomNameInputField.characterLimit = 10;
        maxPlayerInputField.contentType = TMP_InputField.ContentType.IntegerNumber;

        // Set default nama jika kosong atau load dari PlayerPrefs
        string savedName = PlayerPrefs.GetString("PlayerName", "");
        playerNameInputField.text = savedName;
        UpdatePlayerNickname(savedName);

        // Setup Listener InputField & Buttons
        SetupUIListeners();
        CloseAllPanels();

        // Koneksi awal ke Photon Server
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
    }

    private void SetupUIListeners()
    {
        // Input Nama Pemain
        playerNameInputField.onValueChanged.AddListener(UpdatePlayerNickname);

        // Main Menu
        playButton.onClick.AddListener(() => OpenPanel(selectModePanel));
        optionButton.onClick.AddListener(() => OpenPanel(optionPanel));
        creditButton.onClick.AddListener(() => OpenPanel(creditPanel));
        quitButton.onClick.AddListener(QuitGame);

        // Select Mode Panel
        selectModeBackBtn.onClick.AddListener(() => ClosePanel(selectModePanel));
        aiBtn.onClick.AddListener(StartAIMode);
        pvpBtn.onClick.AddListener(OnPvPButtonClicked);

        // PvP Panel
        pvpBackBtn.onClick.AddListener(() => SwitchPanel(pvpPanel, selectModePanel));
        createRoomBtn.onClick.AddListener(() => SwitchPanel(pvpPanel, createRoomPanel));
        joinRoomBtn.onClick.AddListener(() => SwitchPanel(pvpPanel, joinRoomPanel));

        // Create Room Panel
        createBtn.onClick.AddListener(CreateRoom);
        cancelCreateBtn.onClick.AddListener(() => SwitchPanel(createRoomPanel, pvpPanel));

        // Join Room Panel
        joinRoomBackBtn.onClick.AddListener(() => SwitchPanel(joinRoomPanel, pvpPanel));

        // Room Panel
        roomPlayBtn.onClick.AddListener(StartOnlineGame);
        roomExitBtn.onClick.AddListener(LeaveRoom);

        // Option & Credit Close
        optionCloseBtn.onClick.AddListener(() => ClosePanel(optionPanel));
        creditCloseBtn.onClick.AddListener(() => ClosePanel(creditPanel));
    }

    #region UI Navigation Helpers
    private void CloseAllPanels()
    {
        selectModePanel.SetActive(false);
        pvpPanel.SetActive(false);
        createRoomPanel.SetActive(false);
        joinRoomPanel.SetActive(false);
        roomPanel.SetActive(false);
        optionPanel.SetActive(false);
        creditPanel.SetActive(false);
    }

    private void OpenPanel(GameObject panel) => panel.SetActive(true);
    private void ClosePanel(GameObject panel) => panel.SetActive(false);

    private void SwitchPanel(GameObject panelToClose, GameObject panelToOpen)
    {
        panelToClose.SetActive(false);
        panelToOpen.SetActive(true);
    }
    #endregion

    #region Core Menu Functions
    private void UpdatePlayerNickname(string inputName)
    {
        if (string.IsNullOrWhiteSpace(inputName))
        {
            PhotonNetwork.NickName = "Player";
        }
        else
        {
            PhotonNetwork.NickName = inputName;
        }
        PlayerPrefs.SetString("PlayerName", inputName);
    }

    private void StartAIMode()
    {
        // Putuskan koneksi atau masuk mode offline sebelum load scene AI
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }
        SceneManager.LoadScene(level1SceneName);
    }

    private void OnPvPButtonClicked()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("Belum terhubung ke Photon Master Server. Mencoba menghubungkan ulang...");
            PhotonNetwork.ConnectUsingSettings();
            return;
        }

        // Pastikan masuk ke Lobby agar bisa menerima daftar room (OnRoomListUpdate)
        if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }

        SwitchPanel(selectModePanel, pvpPanel);
    }

    private void QuitGame()
    {
        Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
    #endregion

    #region Photon Room Management
    private void CreateRoom()
    {
        string roomName = roomNameInputField.text;
        if (string.IsNullOrWhiteSpace(roomName))
        {
            roomName = "Room_" + Random.Range(100, 999);
        }

        // Validasi Max Player (1 sampai 8)
        int maxPlayers = 4; // Default jika kosong
        if (int.TryParse(maxPlayerInputField.text, out int parsedMax))
        {
            maxPlayers = Mathf.Clamp(parsedMax, 2, 8); // Minimal 2 untuk PvP, maksimal 8
        }

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = (byte)maxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        PhotonNetwork.CreateRoom(roomName, options);
    }

    public void JoinRoomByName(string roomName)
    {
        PhotonNetwork.JoinRoom(roomName);
    }

    private void LeaveRoom()
    {
        PhotonNetwork.LeaveRoom();
    }

    private void StartOnlineGame()
    {
        // Hanya pembuat room (MasterClient) yang bisa memulai game
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.IsOpen = false; // Tutup room saat game mulai
            PhotonNetwork.LoadLevel(level1SceneName);
        }
    }
    #endregion

    #region Photon Callbacks
    public override void OnConnectedToMaster()
    {
        Debug.Log("Terhubung ke Photon Master Server!");
        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedRoom()
    {
        // Tutup CreateRoomPanel atau JoinRoomPanel, lalu buka RoomPanel
        createRoomPanel.SetActive(false);
        joinRoomPanel.SetActive(false);
        roomPanel.SetActive(true);

        // Hanya tampilkan/aktifkan tombol Play untuk Host (MasterClient)
        roomPlayBtn.gameObject.SetActive(PhotonNetwork.IsMasterClient);

        RefreshPlayerList();
    }

    public override void OnLeftRoom()
    {
        roomPanel.SetActive(false);
        pvpPanel.SetActive(true); // Kembali ke PvP panel setelah keluar room
        ClearPlayerList();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RefreshPlayerList();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        RefreshPlayerList();
        // Jika host lama keluar, host baru mendapatkan tombol Play
        roomPlayBtn.gameObject.SetActive(PhotonNetwork.IsMasterClient);
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        foreach (RoomInfo info in roomList)
        {
            // Hapus room dari UI jika ditutup, penuh, atau dihapus dari server
            if (info.RemovedFromList || !info.IsOpen || !info.IsVisible)
            {
                if (roomListItems.ContainsKey(info.Name))
                {
                    Destroy(roomListItems[info.Name]);
                    roomListItems.Remove(info.Name);
                }
                continue;
            }

            // Update atau buat prefab list room baru
            if (roomListItems.ContainsKey(info.Name))
            {
                roomListItems[info.Name].GetComponent<RoomListItem>().Setup(info);
            }
            else
            {
                GameObject newRoomItem = Instantiate(listRoomPrefab, roomListContent);
                newRoomItem.GetComponent<RoomListItem>().Setup(info);
                roomListItems.Add(info.Name, newRoomItem);
            }
        }
    }
    #endregion

    #region Player List UI Helpers
    private void RefreshPlayerList()
    {
        ClearPlayerList();

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            GameObject item = Instantiate(listPlayerPrefab, playerListContent);
            PlayerListItem playerItemScript = item.GetComponent<PlayerListItem>();
            
            // Cek apakah item ini milik pemain lokal (Anda) atau lawan
            bool isLocalPlayer = (player == PhotonNetwork.LocalPlayer);
            playerItemScript.Setup(player.NickName, isLocalPlayer);

            playerListItems.Add(player.ActorNumber, item);
        }
    }

    private void ClearPlayerList()
    {
        foreach (var item in playerListItems.Values)
        {
            Destroy(item);
        }
        playerListItems.Clear();
    }
    #endregion
}