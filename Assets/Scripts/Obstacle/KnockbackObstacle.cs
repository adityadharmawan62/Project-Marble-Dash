using System.Collections;
using UnityEngine;

public class KnockbackObstacle : MonoBehaviour
{
    [Header("Pengaturan Pantulan (Knockback)")]
    [Tooltip("Kekuatan dorongan ke arah menjauhi obstacle")]
    public float knockbackForce = 15f;

    [Tooltip("Kekuatan dorongan ke atas agar player sedikit terangkat")]
    public float upwardForce = 5f;

    [Tooltip("Durasi efek terpental (khusus untuk CharacterController)")]
    public float knockbackDuration = 0.25f;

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
        // Hitung arah pantulan menjauh dari titik tabrakan (hanya sumbu X dan Z)
        Vector3 knockbackDir = (player.transform.position - hitPoint);
        knockbackDir.y = 0f;

        // Antisipasi jika posisi tepat bertumpuk sehingga arah menjadi nol
        if (knockbackDir.sqrMagnitude < 0.001f)
        {
            knockbackDir = (player.transform.position - transform.position);
            knockbackDir.y = 0f;
        }
        knockbackDir.Normalize();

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
}