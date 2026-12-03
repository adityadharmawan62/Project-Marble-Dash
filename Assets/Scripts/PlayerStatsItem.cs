using UnityEngine;
using TMPro;

public class PlayerStatsItem : MonoBehaviour
{
    [Header("=== REFERENSI UI PREFAB ===")]
    [Tooltip("Teks di dalam RankImgPrefab untuk peringkat (1st, 2nd, 3rd, dst)")]
    public TMP_Text rankText;
    [Tooltip("Teks catatan waktu mencapai garis finish (Format: 0.00)")]
    public TMP_Text timeText;
    [Tooltip("Teks nama player dari PlayerNameInput")]
    public TMP_Text playerNameText;

    [Header("=== KHUSUS JUARA 1 ===")]
    [Tooltip("Transform tempat spawn WinnerImg (Gunakan Horizontal Layout Group)")]
    public Transform winnerContent;
    [Tooltip("Prefab gambar simbol pemenang (mahkota/piala)")]
    public GameObject winnerImgPrefab;

    public void SetupStats(int rank, string playerName, float finishTime, int totalWins)
    {
        if (rankText != null)
        {
            rankText.text = FormatOrdinalRank(rank);
        }

        if (playerNameText != null)
        {
            playerNameText.text = playerName;
        }

        if (timeText != null)
        {
            timeText.text = LevelGameManager.FormatRaceTime(finishTime);
        }

        // Bersihkan WinnerContent terlebih dahulu
        if (winnerContent != null)
        {
            foreach (Transform child in winnerContent)
            {
                Destroy(child.gameObject);
            }

            // Spawn WinnerImg sebanyak jumlah total juara 1 dari level sebelumnya hingga saat ini
            if (totalWins > 0 && winnerImgPrefab != null)
            {
                for (int i = 0; i < totalWins; i++)
                {
                    Instantiate(winnerImgPrefab, winnerContent);
                }
            }
        }
    }

    private string FormatOrdinalRank(int rank)
    {
        if (rank <= 0) return rank.ToString();

        int rem100 = rank % 100;
        if (rem100 >= 11 && rem100 <= 13)
        {
            return rank + "th";
        }

        switch (rank % 10)
        {
            case 1: return rank + "st";
            case 2: return rank + "nd";
            case 3: return rank + "rd";
            default: return rank + "th";
        }
    }
}