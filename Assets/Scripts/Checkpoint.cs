using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [Tooltip("Urutan checkpoint. 0 adalah yang pertama, 1 kedua, dst. Penting agar pemain tidak respawn mundur.")]
    public int checkpointIndex; 

    [Tooltip("Titik persis dimana objek akan muncul saat respawn. (Opsional, jika kosong akan pakai posisi trigger ini)")]
    public Transform respawnPoint;

    private void OnTriggerEnter(Collider other)
    {
        PlayerMarbleController marble = other.GetComponent<PlayerMarbleController>();
        
        if (marble != null)
        {
            // Di mode multiplayer, abaikan bola milik lawan (karena posisi respawn lawan diurus oleh komputer lawan sendiri)
            if (marble is PlayerMarbleController player && !player.IsLocalControlled) return;

            Vector3 spawnPosition = (respawnPoint != null) ? respawnPoint.position : transform.position;
            marble.UpdateCheckpoint(spawnPosition, checkpointIndex);
        }
    }
}