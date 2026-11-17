using UnityEngine;
using TMPro; 

public class StatItem : MonoBehaviour
{
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text nameText;

    // Fungsi untuk mengisi data saat prefab di-spawn
    public void SetData(int rank, string objectName)
    {
        rankText.text = "#" + rank.ToString();
        nameText.text = objectName;
    }
}