using UnityEngine;
using UnityEngine.UI; // <-- TAMBAHKAN INI UNTUK KOMPONEN IMAGE
using TMPro;

public class PlayerStatsItem : MonoBehaviour
{
    [Header("=== DATABASE GAMBAR PERINGKAT ===")]
    [Tooltip("Komponen Image dari RankImgPrefab yang ada di dalam prefab ini")]
    public Image rankIconImage;
    [Tooltip("Database Sprite berdasarkan Rank:\nElement 0 = Rank 1 (Emas)\nElement 1 = Rank 2 (Perak)\nElement 2 = Rank 3 (Perunggu)\nElement 3 = Rank 4 ke atas (Selain 3 Besar)")]
    public Sprite[] rankBadgeSprites;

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

    public void SetupStats(int rank, string playerName, float finishTime, int totalWins, Sprite overrideRankSprite = null)
    {
        // 1. Atur Gambar RankImgPrefab berdasarkan database
        if (rankIconImage != null)
        {
            if (overrideRankSprite != null)
            {
                // Menggunakan sprite dari database FinishSystem jika diisi
                rankIconImage.sprite = overrideRankSprite;
            }
            else if (rankBadgeSprites != null && rankBadgeSprites.Length > 0)
            {
                // Rank 1 -> index 0, Rank 2 -> index 1, Rank 3 -> index 2, Rank 4+ -> index 3 (elemen terakhir)
                int spriteIndex = Mathf.Clamp(rank - 1, 0, rankBadgeSprites.Length - 1);
                if (rankBadgeSprites[spriteIndex] != null)
                {
                    rankIconImage.sprite = rankBadgeSprites[spriteIndex];
                }
            }
        }

        // 2. Atur Teks Peringkat
        if (rankText != null)
        {
            rankText.text = FormatOrdinalRank(rank);
        }

        // 3. Atur Nama Player
        if (playerNameText != null)
        {
            playerNameText.text = playerName;
        }

        // 4. Atur Catatan Waktu
        if (timeText != null)
        {
            timeText.text = LevelGameManager.FormatRaceTime(finishTime);
        }

        // 5. Bersihkan dan Spawn WinnerImg sebanyak total Juara 1
        if (winnerContent != null)
        {
            foreach (Transform child in winnerContent)
            {
                Destroy(child.gameObject);
            }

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