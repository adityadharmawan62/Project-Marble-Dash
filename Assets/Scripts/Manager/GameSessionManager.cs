// using System.Collections.Generic;
// using System.Linq;
// using UnityEngine;

// [System.Serializable]
// public class PlayerSessionData
// {
//     public string id;
//     public string playerName;
//     public int marbleIndex;
//     public int wins;
//     public bool isAI;
// }

// public class GameSessionManager : MonoBehaviour
// {
//     public static GameSessionManager Instance { get; private set; }

//     [Header("=== KONFIGURASI LEVEL ===")]
//     [Tooltip("Daftar nama scene level secara berurutan (Minimal 3 level)")]
//     public string[] levelSceneNames = { "Level1", "Level2", "Level3" };
//     public int currentLevelIndex = 0;

//     private Dictionary<string, PlayerSessionData> sessionPlayers = new Dictionary<string, PlayerSessionData>();

//     private void Awake()
//     {
//         if (Instance == null)
//         {
//             Instance = this;
//             DontDestroyOnLoad(gameObject);
//         }
//         else
//         {
//             Destroy(gameObject);
//         }
//     }

//     public bool IsFinalLevel => currentLevelIndex >= levelSceneNames.Length - 1;

//     public string GetNextLevelName()
//     {
//         int nextIdx = currentLevelIndex + 1;
//         if (nextIdx < levelSceneNames.Length)
//         {
//             return levelSceneNames[nextIdx];
//         }
//         return "";
//     }

//     public void AdvanceLevelIndex()
//     {
//         currentLevelIndex++;
//     }

//     public void ResetSession()
//     {
//         currentLevelIndex = 0;
//         sessionPlayers.Clear();
//     }

//     public void RegisterOrUpdatePlayer(string id, string playerName, int marbleIndex, bool isAI)
//     {
//         if (!sessionPlayers.ContainsKey(id))
//         {
//             sessionPlayers[id] = new PlayerSessionData
//             {
//                 id = id,
//                 playerName = playerName,
//                 marbleIndex = marbleIndex,
//                 wins = 0,
//                 isAI = isAI
//             };
//         }
//         else
//         {
//             sessionPlayers[id].playerName = playerName;
//             sessionPlayers[id].marbleIndex = marbleIndex;
//         }
//     }

//     public void AddFirstPlaceWin(string id)
//     {
//         if (sessionPlayers.ContainsKey(id))
//         {
//             sessionPlayers[id].wins++;
//         }
//     }

//     public int GetPlayerWins(string id)
//     {
//         return sessionPlayers.ContainsKey(id) ? sessionPlayers[id].wins : 0;
//     }

//     public PlayerSessionData GetPlayerData(string id)
//     {
//         return sessionPlayers.ContainsKey(id) ? sessionPlayers[id] : null;
//     }

//     /// <summary>
//     /// Mengurutkan semua peserta berdasarkan jumlah Juara 1 terbanyak
//     /// </summary>
//     public List<PlayerSessionData> GetSortedStandings()
//     {
//         return sessionPlayers.Values
//             .OrderByDescending(p => p.wins)
//             .ThenBy(p => p.isAI) // Prioritaskan player asli jika seri
//             .ToList();
//     }

//     /// <summary>
//     /// Mengecek apakah pemuncak klasemen memiliki jumlah menang lebih banyak dari peringkat 2
//     /// </summary>
//     public bool HasClearChampion()
//     {
//         var standings = GetSortedStandings();
//         if (standings.Count == 0) return false;
//         if (standings.Count == 1) return standings[0].wins > 0;
//         return standings[0].wins > standings[1].wins;
//     }
// }