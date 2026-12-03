// using UnityEngine;
// using UnityEngine.UI;
// using TMPro;
// using Photon.Realtime;

// public class RoomListItem : MonoBehaviour
// {
//     [SerializeField] private TMP_Text roomNameText;
//     [SerializeField] private TMP_Text maxPlayerText;
//     [SerializeField] private Button joinBtn;

//     private string targetRoomName;

//     private void Start()
//     {
//         joinBtn.onClick.AddListener(OnJoinClicked);
//     }

//     public void Setup(RoomInfo info)
//     {
//         targetRoomName = info.Name;
//         roomNameText.text = info.Name;
//         maxPlayerText.text = $"{info.PlayerCount} / {info.MaxPlayers}";
//     }

//     private void OnJoinClicked()
//     {
//         MainMenuManager.Instance.JoinRoomByName(targetRoomName);
//     }
// }