using System.Collections.Generic;
using UnityEngine;

public class FinishSystem : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject finishUIPanel; // Panel UI utama yang akan muncul
    [SerializeField] private Transform statsContainer;   // GameObject dengan Vertical Layout Group
    [SerializeField] private GameObject statPrefab;      // Prefab UI Stats

    private int currentRank = 1;
    // Menggunakan HashSet agar objek yang sama tidak mentrigger garis finish lebih dari 1 kali
    private HashSet<GameObject> finishedObjects = new HashSet<GameObject>();

    private void Start()
    {
        // Pastikan panel UI disembunyikan saat game dimulai
        if (finishUIPanel != null)
        {
            finishUIPanel.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Memastikan objek belum pernah melewati garis finish sebelumnya
        if (!finishedObjects.Contains(other.gameObject))
        {
            finishedObjects.Add(other.gameObject);

            // Spawn prefab UI ke dalam container
            SpawnStatUI(other.gameObject.name, currentRank);
            currentRank++;

            // Jika objek yang masuk memiliki tag "Player", munculkan UI Finish
            if (other.CompareTag("Player"))
            {
                finishUIPanel.SetActive(true);
            }
        }
    }

    private void SpawnStatUI(string objectName, int rank)
    {
        // Instantiate prefab dan jadikan statsContainer sebagai parent-nya
        GameObject newStat = Instantiate(statPrefab, statsContainer);
        
        // Ambil komponen StatItem dari prefab yang baru dibuat lalu set datanya
        StatItem statItem = newStat.GetComponent<StatItem>();
        if (statItem != null)
        {
            statItem.SetData(rank, objectName);
        }
        else
        {
            Debug.LogWarning("Komponen StatItem tidak ditemukan pada Prefab!");
        }
    }
}