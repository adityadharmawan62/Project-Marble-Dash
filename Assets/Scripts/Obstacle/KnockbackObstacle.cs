using System.Collections;
using UnityEngine;

public class KnockbackObstacle : MonoBehaviour
{
    public enum PushDirectionAxis
    {
        Depan_Z_Positif,     // transform.forward (Panah Biru)
        Belakang_Z_Negatif,  // -transform.forward
        Kanan_X_Positif,     // transform.right (Panah Merah)
        Kiri_X_Negatif       // -transform.right
    }

    [Header("Pengaturan Pantulan (Knockback)")]
    [Tooltip("Kekuatan dorongan")]
    public float knockbackForce = 15f;

    [Tooltip("Kekuatan dorongan ke atas agar player sedikit terangkat")]
    public float upwardForce = 5f;

    [Tooltip("Durasi efek terpental (khusus untuk CharacterController)")]
    public float knockbackDuration = 0.25f;

    [Header("Pengaturan Arah (Satu Arah)")]
    [Tooltip("Centang jika ingin knockback mendorong ke satu arah tetap saja")]
    public bool useSingleDirection = false;

    [Tooltip("Pilih sumbu arah dorongan jika Use Single Direction dicentang")]
    public PushDirectionAxis pushAxis = PushDirectionAxis.Depan_Z_Positif;

    [Header("Pengaturan Target")]
    [Tooltip("Tag milik objek Player")]
    public string playerTag = "Player";

    // Mendeteksi tabrakan fisik standar (Is Trigger = false)
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(playerTag))
        {
            ApplyKnockback(collision.gameObject, collision.contacts[0].point);
        }
    }

    // Mendeteksi tabrakan jika collider menggunakan Trigger (Is Trigger = true)
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            ApplyKnockback(other.gameObject, other.ClosestPoint(transform.position));
        }
    }

    private void ApplyKnockback(GameObject player, Vector3 hitPoint)
    {
        Vector3 knockbackDir;

        if (useSingleDirection)
        {
            // MODE BARU: Dorong lurus mengikuti sumbu yang dipilih di Inspector
            knockbackDir = GetSelectedDirection();
        }
        else
        {
            // MODE LAMA: Hitung arah pantulan menjauh dari titik tabrakan (hanya sumbu X dan Z)
            knockbackDir = (player.transform.position - hitPoint);
            knockbackDir.y = 0f;

            // Antisipasi jika posisi tepat bertumpuk sehingga arah menjadi nol
            if (knockbackDir.sqrMagnitude < 0.001f)
            {
                knockbackDir = (player.transform.position - transform.position);
                knockbackDir.y = 0f;
            }
            knockbackDir.Normalize();
        }

        // Gabungkan arah horizontal dengan dorongan ke atas
        Vector3 finalVelocity = (knockbackDir * knockbackForce) + (Vector3.up * upwardForce);

        // OPSI 1: Jika Player menggunakan Rigidbody
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        if (playerRb != null && !playerRb.isKinematic)
        {
            // Reset kecepatan sesaat agar pantulan selalu konsisten
            playerRb.linearVelocity = Vector3.zero; 
            playerRb.AddForce(finalVelocity, ForceMode.Impulse);
            return;
        }

        // OPSI 2: Jika Player menggunakan CharacterController
        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null)
        {
            StartCoroutine(CharacterControllerKnockback(controller, finalVelocity));
        }
    }

    // Fungsi pembantu untuk mengambil vektor arah berdasarkan pilihan enum
    private Vector3 GetSelectedDirection()
    {
        Vector3 dir = Vector3.forward;

        switch (pushAxis)
        {
            case PushDirectionAxis.Depan_Z_Positif:
                dir = transform.forward;
                break;
            case PushDirectionAxis.Belakang_Z_Negatif:
                dir = -transform.forward;
                break;
            case PushDirectionAxis.Kanan_X_Positif:
                dir = transform.right;
                break;
            case PushDirectionAxis.Kiri_X_Negatif:
                dir = -transform.right;
                break;
        }

        dir.y = 0f;
        return dir.normalized;
    }

    // Coroutine untuk mendorong CharacterController secara halus selama durasi tertentu
    private IEnumerator CharacterControllerKnockback(CharacterController controller, Vector3 velocity)
    {
        float timer = 0f;
        while (timer < knockbackDuration)
        {
            if (controller != null && controller.enabled)
            {
                // Melemahkan dorongan secara bertahap seiring waktu
                Vector3 currentPush = Vector3.Lerp(velocity, Vector3.zero, timer / knockbackDuration);
                controller.Move(currentPush * Time.deltaTime);
            }
            timer += Time.deltaTime;
            yield return null;
        }
    }

    // Menggambar indikator arah dorongan di Scene View Unity
    private void OnDrawGizmos()
    {
        // Hanya tampilkan garis panah jika mode satu arah aktif
        if (!useSingleDirection) return;

        Vector3 startPos = transform.position;
        Vector3 direction = GetSelectedDirection();
        float arrowLength = 2.5f;
        Vector3 endPos = startPos + (direction * arrowLength);

        // Warna garis utama (Kuning terang agar mudah terlihat)
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(startPos, endPos);

        // Menggambar kepala panah di ujung garis
        float arrowHeadLength = 0.5f;
        float arrowHeadAngle = 25f;

        Vector3 rightWing = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 180 + arrowHeadAngle, 0) * Vector3.forward;
        Vector3 leftWing = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 180 - arrowHeadAngle, 0) * Vector3.forward;

        Gizmos.DrawLine(endPos, endPos + rightWing * arrowHeadLength);
        Gizmos.DrawLine(endPos, endPos + leftWing * arrowHeadLength);
    }
}