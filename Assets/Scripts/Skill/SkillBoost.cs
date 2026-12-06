using UnityEngine;

public class SkillBoost : MonoBehaviour
{
    [Header("Pengaturan Boost")]
    [Tooltip("2 = Kecepatan 2x lipat")]
    public float speedMultiplier = 2f;
    [Tooltip("Berapa lama efek boost bertahan (detik)")]
    public float boostDuration = 2.5f;

    [Header("Arah Dorongan")]
    [Tooltip("Centang jika pad memaksa bola melesat ke arah panah objek ini (sumbu Z / Biru). Jika tidak dicentang, bola melesat sesuai arah gerak player.")]
    public bool forcePadDirection = true;

    private void OnTriggerEnter(Collider other)
    {
        // Cari komponen PlayerMarbleController pada objek yang menyentuh pad
        if (other.TryGetComponent(out PlayerMarbleController player))
        {
            // Hanya eksekusi di client pemilik bola tersebut (aman untuk Photon PUN 2)
            if (!player.IsLocalControlled) return;

            Vector3 direction = forcePadDirection ? transform.forward : Vector3.zero;
            player.ActivateSpeedBoost(speedMultiplier, boostDuration, direction);
        }
    }

    // Visualisasi arah panah boost di Scene View Unity
    private void OnDrawGizmos()
    {
        if (!forcePadDirection) return;

        Gizmos.color = Color.cyan;
        Vector3 start = transform.position + Vector3.up * 0.2f;
        Gizmos.DrawRay(start, transform.forward * 2f);
        Gizmos.DrawSphere(start + transform.forward * 2f, 0.15f);
    }
}