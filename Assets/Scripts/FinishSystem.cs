using System.Collections.Generic;
using UnityEngine;

public class FinishSystem : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject finishUIPanel; // Panel UI utama yang akan muncul secara lokal
    [SerializeField] private Transform statsContainer;   // GameObject dengan Vertical Layout Group
    [SerializeField] private GameObject statPrefab;      // Prefab UI Stats

    private int currentRank = 1;
    private HashSet<GameObject> finishedObjects = new HashSet<GameObject>();

    private void Start()
    {
        if (finishUIPanel != null)
        {
            finishUIPanel.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!finishedObjects.Contains(other.gameObject))
        {
            MarbleController marble = other.GetComponent<MarbleController>();
            if (marble == null) return; // Abaikan objek selain Player/NPC

            finishedObjects.Add(other.gameObject);

            // Spawn prefab UI ke dalam container menggunakan nama GameObject yang sudah di-set
            SpawnStatUI(other.gameObject.name, currentRank);
            currentRank++;

            if (other.CompareTag("Player") && marble.IsLocalControlled)
            {
                if (finishUIPanel != null)
                {
                    finishUIPanel.SetActive(true);
                }

                // Buka kunci kursor mouse agar pemain bisa klik tombol di Finish UI
                if (Camera.main != null && Camera.main.TryGetComponent(out CameraController camCtrl))
                {
                    camCtrl.UnlockCursor();
                }
            }
        }
    }

    private void SpawnStatUI(string objectName, int rank)
    {
        GameObject newStat = Instantiate(statPrefab, statsContainer);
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