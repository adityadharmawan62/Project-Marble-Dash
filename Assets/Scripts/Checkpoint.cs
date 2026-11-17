using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [Tooltip("Urutan checkpoint. 0 adalah yang pertama, 1 kedua, dst. Penting agar pemain tidak respawn mundur.")]
    public int checkpointIndex; 

    [Tooltip("Titik persis dimana objek akan muncul saat respawn. (Opsional, jika kosong akan pakai posisi trigger ini)")]
    public Transform respawnPoint;

    private void OnTriggerEnter(Collider other)
    {
        // Cek apakah objek yang menabrak memiliki MarbleController
        MarbleController marble = other.GetComponent<MarbleController>();
        
        if (marble != null)
        {
            // Tentukan posisi respawn. Jika respawnPoint ditentukan di inspector, gunakan itu. Jika tidak, gunakan posisi object ini.
            Vector3 spawnPosition = (respawnPoint != null) ? respawnPoint.position : transform.position;
            
            // Kirim data ke controller
            marble.UpdateCheckpoint(spawnPosition, checkpointIndex);
        }
    }
}